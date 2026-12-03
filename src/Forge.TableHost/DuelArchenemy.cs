using Planeswalker.ForgeAot;
using Planeswalker.ForgeConsole;
using Planeswalker.TableHost;

public sealed partial class HeadlessMatch
{
    public static HeadlessMatch CreateArchenemy(CardDatabase db,byte[] types,byte[] messages,DuelDeck player,DuelDeck boss,
        DuelDeck[] allies,string[] allyNames,long seed,Action<string>? log=null)
    {
        if(allies.Length>2||allyNames.Length!=allies.Length)
            throw new ArgumentException("魔王对局允许零至两位同行伙伴，每位伙伴必须有自己的套牌。");
        if(player.Commanders.Length==0&&player.Main.Length<60)
            throw new ArgumentException("普通牌盒至少需要六十张主牌。");
        if(boss.Commanders.Length==0||allies.Any(deck=>deck.Commanders.Length==0))
            throw new ArgumentException("魔王和同行伙伴需要登记指挥官。");
        return new HeadlessMatch(db,types,ReadDuelLocalization(messages),player,boss,seed,log,TableBotStyle.Balanced,false,allies,allyNames);
    }

    bool FriendlySeat(JValue player,int seat)
    {
        if(archenemyRoster==null)return ReferenceEquals(player.Reference,g.Players[seat].Reference);
        return player.Reference!=null && C(g.Players[seat],"sameTeam","("+BotPlayer+")Z",player).Int!=0;
    }

    int OpposingSeat(int seat)=>seat==1?0:1;

    void BindRaidSharedLife()
    {
        const string player="forge/game/player/Player", view="Lforge/game/player/PlayerView;";
        g.Rt.Bind(player,"shareLifeWithTeam","()V",(rt,receiver,_)=>{
            var total=C(receiver,"getLife","()I");
            foreach(var member in Items(C(receiver,"getTeamMates","(Z)Lforge/game/player/PlayerCollection;",JValue.I(0)))){
                var before=C(member,"getLife","()I");
                if(before.Int==total.Int)continue;
                rt.PutField(member,player,"life","I",total);
                C(C(member,"getView","()"+view),"updateLife","("+BotPlayer+")V",member);
                var change=g.New("forge/game/event/GameEventPlayerLivesChanged","("+BotPlayer+"II)V",member,before,total);
                C(g.Game,"fireEvent","(Lforge/game/event/Event;)V",change);
            }
            return JHostResult.Complete();
        });
    }

    void BindRaidTriggerZones()
    {
        const string owner="forge/game/trigger/TriggerHandler", check="isTriggerActive";
        const string signature="(Lforge/game/trigger/Trigger;)Z";
        var original=g.Rt.Program.Classes[owner].Methods[check+signature];
        g.Rt.Bind(owner,check,signature,(_,receiver,args)=>{
            var trigger=args[0];
            // Most triggers in a Commander deck require the battlefield. Test the
            // engine's own zone predicate first. Delayed triggers have no such gate.
            if(C(trigger,"getSpawningAbility","()Lforge/game/spellability/SpellAbility;").Reference==null){
                var host=C(trigger,"getHostCard","()Lforge/game/card/Card;");
                var zone=C(g.Game,"getZoneOf","(Lforge/game/card/Card;)Lforge/game/zone/Zone;",host);
                if(C(trigger,"zonesCheck","(Lforge/game/zone/Zone;)Z",zone).Int==0)
                    return JHostResult.Complete(JValue.I(0));
            }
            return JHostResult.Schedule(new JFrame(original,receiver,args));
        });
    }

    void BindRaidViewUpdates()
    {
        // The Unity table builds its own view and quotes playable cards from live zones
        // in CollectActions. Only the Forge desktop client's virtual Flashback panel
        // consumes these notifications. Rebuilding that panel on every zone change
        // otherwise scans all four players' graveyards and exile a second time.
        g.Rt.Bind("forge/game/player/Player","updateFlashbackForView","()V",(_,_,_)=>JHostResult.Complete());
        g.Rt.Bind("forge/game/player/PlayerView","updateFlashback","("+BotPlayer+")V",(_,_,_)=>JHostResult.Complete());
    }

    void BindRaidCommanderProperties()
    {
        const string owner="forge/game/card/CardProperty", method="cardHasProperty";
        const string signature="(Lforge/game/card/Card;Ljava/lang/String;Lforge/game/player/Player;Lforge/game/card/Card;Lforge/game/CardTraitBase;)Z";
        var original=g.Rt.Program.Classes[owner].Methods[method+signature];
        g.Rt.Bind(owner,method,signature,(rt,receiver,args)=>{
            // Re-read the live card for these common restriction checks.
            string property=args[1].Reference==null?"":rt.StringValue(args[1]);
            var card=args[0];
            if(card.Reference!=null&&property is "IsCommander" or "YouOwn" or "nonLand"){
                if(B(card,"isPhasedOut"))return JHostResult.Complete(JValue.I(0));
                if(property=="IsCommander")return JHostResult.Complete(C(card,"isCommander","()Z"));
                if(property=="nonLand"){
                    var type=C(card,"getType","()Lforge/card/CardTypeView;");
                    return JHostResult.Complete(JValue.I(C(type,"hasStringType","(Ljava/lang/String;)Z",g.S("Land")).Int==0?1:0));
                }
                var player=C(card,"getOwner","()Lforge/game/player/Player;");
                if(player.Reference!=null)return JHostResult.Complete(C(player,"equals","(Ljava/lang/Object;)Z",args[2]));
            }
            return JHostResult.Schedule(new JFrame(original,receiver,args));
        });
    }

    void BindRaidGraveyardCount()
    {
        const string owner="forge/game/ability/AbilityUtils", method="xCount";
        const string argsType="(Lforge/game/card/Card;Ljava/lang/String;Lforge/game/CardTraitBase;)I";
        const string query="ValidGraveyard Card.OppOwn";
        var original=g.Rt.Program.Classes[owner].Methods[method+argsType];
        var graveyard=g.Enum("forge/game/zone/ZoneType","Graveyard");
        var effect=g.Enum("forge/card/GamePieceType","EFFECT");
        g.Rt.Bind(owner,method,argsType,(rt,receiver,args)=>{
            if(rt.TryCountStaticCards(args[0],args[1],args[2],out var counted))return JHostResult.Complete(counted);
            var trait=args[2];
            if(trait.Reference?.ClassName!="forge/game/staticability/StaticAbility"||args[1].Reference==null)
                return JHostResult.Schedule(new JFrame(original,receiver,args));
            var expression=rt.StringValue(args[1]);
            if(expression!=query&&expression!="Count$"+query)return JHostResult.Schedule(new JFrame(original,receiver,args));
            var changed=S(owner,"applyAbilityTextChangeEffects","(Ljava/lang/String;Lforge/game/CardTraitBase;)Ljava/lang/String;",args[1],trait);
            if(rt.StringValue(changed)!=expression)return JHostResult.Schedule(new JFrame(original,receiver,args));

            // Characteristic-defining abilities read current graveyards, including while their source is hidden.
            // Resolve each owner's opponent list once for this count, including eliminated players and teams.
            var source=C(trait,"getHostCard","()"+BotCard);
            var controller=C(source,"getController","()"+BotPlayer);
            var cards=Items(C(g.Game,"getCardsIn","(Lforge/game/zone/ZoneType;)Lforge/game/card/CardCollectionView;",graveyard));
            var owners=new Dictionary<JObject,bool>();
            int count=0;
            foreach(var card in cards){
                const string cardClass="forge/game/card/Card";
                if(ReferenceEquals(rt.GetField(card,cardClass,"gamePieceType","Lforge/card/GamePieceType;").Reference,effect.Reference)||
                    rt.GetField(card,cardClass,"phasedOut",BotPlayer).Reference!=null)continue;
                var player=rt.GetField(card,cardClass,"owner",BotPlayer);
                if(player.Reference==null)return JHostResult.Schedule(new JFrame(original,receiver,args));
                if(!owners.TryGetValue(player.Reference,out bool opponent)){
                    var others=C(player,"getOpponents","()Lforge/game/player/PlayerCollection;");
                    owners[player.Reference]=opponent=C(others,"contains","(Ljava/lang/Object;)Z",controller).Int!=0;
                }
                if(opponent)count++;
            }
            return JHostResult.Complete(JValue.I(count));
        });
    }

    void BindRaidTurnOrder()
    {
        const string trait="forge/game/staticability/StaticAbility", modes="forge/game/staticability/StaticAbilityMode";
        const string reverse="forge/game/staticability/StaticAbilityTurnPhaseReversed";
        const string set="(Ljava/util/Set;)V", check="(Lforge/game/player/Player;Lforge/game/staticability/StaticAbilityMode;)Z";
        var change=g.Rt.Program.Classes[trait].Methods["setMode"+set];
        var original=g.Rt.Program.Classes[reverse].Methods["anyTurnPhaseReversed"+check];
        var turn=g.Enum(modes,"TurnReversed");
        var phase=g.Enum(modes,"PhaseReversed");
        bool sawTurn=false,sawPhase=false;
        // Forge assigns modes when it creates or copies a static ability. Once a reversal
        // exists, let Forge evaluate its zone, conditions and parity on every lookup.
        g.Rt.Bind(trait,"setMode",set,(_,receiver,args)=>{
            var values=args[0];
            if(values.Reference!=null){
                if(!sawTurn)sawTurn=C(values,"contains","(Ljava/lang/Object;)Z",turn).Int!=0;
                if(!sawPhase)sawPhase=C(values,"contains","(Ljava/lang/Object;)Z",phase).Int!=0;
            }
            return JHostResult.Schedule(new JFrame(change,receiver,args));
        });
        g.Rt.Bind(reverse,"anyTurnPhaseReversed",check,(_,receiver,args)=>
            (!sawTurn&&ReferenceEquals(args[1].Reference,turn.Reference)||!sawPhase&&ReferenceEquals(args[1].Reference,phase.Reference))
                ?JHostResult.Complete(JValue.I(0))
                :JHostResult.Schedule(new JFrame(original,receiver,args)));
    }

    void BindRaidReplacementScan()
    {
        const string owner="forge/game/replacement/ReplacementHandler", visit="lambda$getReplacementList$0";
        const string signature="(Lforge/game/card/CardCollection;Lforge/game/replacement/ReplacementType;Ljava/util/Map;Lforge/game/replacement/ReplacementLayer;Ljava/util/List;Lforge/game/card/Card;)Z";
        var original=g.Rt.Program.Classes[owner].Methods[visit+signature];
        var moved=g.Enum("forge/game/replacement/ReplacementType","Moved");
        var previousBoard=g.Enum("forge/game/ability/AbilityKey","LastStateBattlefield");
        g.Rt.Bind(owner,visit,signature,(_,receiver,args)=>{
            // Forge can substitute hypothetical entrants and last-known cards for zone moves.
            // Only short-circuit when it would inspect the current card itself.
            var card=args[5];
            if(args[0].Reference==null&&(!ReferenceEquals(args[1].Reference,moved.Reference)||
                C(args[2],"get","(Ljava/lang/Object;)Ljava/lang/Object;",previousBoard).Reference==null)){
                var effects=C(card,"getReplacementEffects","()Lforge/util/collect/FCollectionView;");
                if(B(effects,"isEmpty"))return JHostResult.Complete(JValue.I(1));
            }
            return JHostResult.Schedule(new JFrame(original,receiver,args));
        });
    }
}
