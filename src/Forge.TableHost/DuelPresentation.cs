using Planeswalker.Core;
using Planeswalker.ForgeAot;
using Planeswalker.TableHost;

public sealed partial class HeadlessMatch
{
    Action<BotTableMotion>? botMotion;
    Action<MatchView>? progressView;
    Func<bool>? canStreamPresentation;
    bool pendingProgress, turnChanged;
    int projectedTableSize;
    long lastProgress;

    internal void StreamPresentation(Action<BotTableMotion> onMotion,Action<MatchView> onProgress,Func<bool> canStream)
    {
        if(phaseLesson!=null)return;
        botMotion=onMotion;
        progressView=onProgress;
        canStreamPresentation=canStream;
        const string game="forge/game/Game", fire="(Lforge/game/event/Event;)V";
        var original=g.Rt.Program.Classes[game].Methods["fireEvent"+fire];
        g.Rt.Bind(game,"fireEvent",fire,(_,receiver,args)=>{
            if(!opening&&canStream())ObserveMotion(args[0]);
            return JHostResult.Schedule(new JFrame(original,receiver,args));
        });
    }

    void ObserveMotion(JValue message)
    {
        switch(message.Reference?.ClassName){
            case "forge/game/event/GameEventTurnBegan":
                turnChanged=pendingProgress=true;
                if(AnimatedSeat(C(message,"turnOwner","()Lforge/game/player/PlayerView;")) is int turningSeat)
                    botMotion!(new(BotMotionKind.Turn,Director:turningSeat==0,Seat:turningSeat));
                break;
            case "forge/game/event/GameEventCardChangeZone":
                var to=C(message,"to","()Lforge/game/zone/ZoneView;");
                if(to.Reference==null)break;
                string zone=MotionZone(to);
                if(zone is not ("Battlefield" or "Hand"))break;
                if(AnimatedSeat(C(to,"player","()Lforge/game/player/PlayerView;")) is not int movingSeat)break;
                string origin=MotionZone(C(message,"from","()Lforge/game/zone/ZoneView;"));
                if(zone=="Hand"){
                    if(origin=="Library")SendMotion(new(BotMotionKind.Draw,Director:movingSeat==0,Seat:movingSeat));
                }else if(origin!="Battlefield"){
                    var card=C(message,"card","()Lforge/game/card/CardView;");
                    SendMotion(new(BotMotionKind.Enter,PublicMotionCard(card,zone),origin,movingSeat==0,movingSeat));
                }
                break;
            case "forge/game/event/GameEventSpellAbilityCast":
                var stack=C(message,"si","()Lforge/game/spellability/StackItemView;");
                // The stack shows every trigger. On crowded tables, avoid a
                // separate animation and full board projection for each one.
                if(projectedTableSize>=100&&B(stack,"isTrigger"))break;
                if(AnimatedSeat(C(stack,"getActivatingPlayer","()Lforge/game/player/PlayerView;")) is not int castingSeat)break;
                var spell=C(message,"sa","()Lforge/game/spellability/SpellAbilityView;");
                var host=C(spell,"getHostCard","()Lforge/game/card/CardView;");
                if(B(spell,"isSpell"))SendMotion(SpellMotion(stack,host,castingSeat));
                else SendMotion(new(BotMotionKind.Activate,PublicMotionCard(host,"Stack"),Director:castingSeat==0,Seat:castingSeat));
                break;
        }
    }

    BotTableMotion SpellMotion(JValue view, JValue host, int seat)
    {
        var card = PublicMotionCard(host, "Stack");
        var cast = new BotTableMotion(BotMotionKind.Cast, card, Director: seat == 0, Seat: seat);
        // At the cast event the new item is at the top. The live source
        // remembers its pre-stack zone even after advancing to a new object.
        var entry = C(g.Stack, "peek", "()Lforge/game/spellability/SpellAbilityStackInstance;");
        if (entry.Reference == null || C(entry, "getId", "()I").Int != C(view, "getId", "()I").Int) return cast;
        var ability = C(entry, "getSpellAbility", "()Lforge/game/spellability/SpellAbility;");
        if (B(ability, "isCopied")) return cast with { Kind = BotMotionKind.Copy };
        var source = C(entry, "getSourceCard", "()Lforge/game/card/Card;");
        var origin = C(source, "getCastFrom", "()Lforge/game/zone/Zone;");
        if (origin.Reference == null) return cast;
        string zone = g.Rt.InspectEnumName(C(origin, "getZoneType", "()Lforge/game/zone/ZoneType;")) ?? "";
        card.preparedCopy = zone == "Exile" && host.Reference != null && !B(host,"isFaceDown") && B(source, "isToken") &&
            g.Rt.InspectEnumName(C(source, "getCurrentStateName", "()Lforge/card/CardStateName;")) == "PreparedSpell";
        return cast with { Origin = zone, OriginSeat = Seat(C(origin, "getPlayer", "()Lforge/game/player/Player;")) };
    }

    void SendMotion(BotTableMotion motion)
    {
        pendingProgress=true;
        botMotion!(motion);
    }

    int? AnimatedSeat(JValue view)
    {
        if(view.Reference==null)return null;
        int id=C(view,"getId","()I").Int;
        if(archenemyRoster!=null)return id>0&&id<g.Players.Count||id==0&&DirectorControls()?id:null;
        if(DirectorControls()&&id==C(g.Players[0],"getId","()I").Int)return 0;
        return id==C(g.Players[1],"getId","()I").Int?1:null;
    }
    string MotionZone(JValue zone)=>zone.Reference==null?"":g.Rt.InspectEnumName(C(zone,"zoneType","()Lforge/game/zone/ZoneType;"))??"";

    CardView PublicMotionCard(JValue card,string zone)
    {
        if(card.Reference==null)return new CardView{name="面朝下的牌",zone=zone};
        var face=C(card,"getCurrentState","()Lforge/game/card/CardView$CardStateView;");
        return new CardView{id=C(card,"getId","()I").Int,zone=zone,
            name=B(card,"isFaceDown")?"面朝下的牌":Name(card),land=face.Reference!=null&&B(face,"isLand")};
    }

    void PublishProgressIfDue()
    {
        if(!pendingProgress||Waiting||progressView==null||canStreamPresentation?.Invoke()!=true)return;
        long now=System.Diagnostics.Stopwatch.GetTimestamp();
        int frequency=projectedTableSize>=100?4:12;
        if(!turnChanged&&now-lastProgress<System.Diagnostics.Stopwatch.Frequency/frequency)return;
        pendingProgress=turnChanged=false;
        lastProgress=now;
        progressView(ProjectTable());
    }
}
