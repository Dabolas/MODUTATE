using Planeswalker.ForgeAot;
using System.Runtime.CompilerServices;

public sealed partial class HeadlessMatch
{
    readonly HashSet<JObject> unseenRaidReplacements=new();
    readonly HashSet<JObject> seenRaidMoveLayers=new();
    readonly ConditionalWeakTable<JObject,object> trackedRaidMoveEffects=new();
    readonly List<WeakReference<JObject>> raidMoveEffects=new();
    static readonly object RaidMoveEffectMarker=new();
    JValue raidTapEvent,raidProduceEvent;

    void TrackRaidReplacements()
    {
        const string type="forge/game/replacement/ReplacementType", effect="forge/game/replacement/ReplacementEffect";
        const string typeValue="L"+type+";", layerValue="Lforge/game/replacement/ReplacementLayer;";
        const string signature="("+typeValue+")V", layerSignature="("+layerValue+")V";
        var moved=g.Enum(type,"Moved");
        var addCounter=g.Enum(type,"AddCounter");
        raidTapEvent=g.Enum(type,"Tap");
        raidProduceEvent=g.Enum(type,"ProduceMana");
        // These replacements are created by scripts or explicit effects.
        // Other events (such as stun-counter Untap) can materialize while Forge
        // enumerates card traits and must always use its normal lookup.
        foreach(var mode in new[]{raidTapEvent,raidProduceEvent,g.Enum(type,"BeginPhase"),g.Enum(type,"BeginTurn"),
            g.Enum(type,"AssignDealDamage"),g.Enum(type,"DealtDamage")})
            unseenRaidReplacements.Add(mode.Reference!);
        var assign=g.Rt.Program.Classes[effect].Methods["setMode"+signature];
        g.Rt.Bind(effect,"setMode",signature,(_,receiver,args)=>{
            if(args[0].Reference is {} mode)unseenRaidReplacements.Remove(mode);
            if((ReferenceEquals(args[0].Reference,moved.Reference)||ReferenceEquals(args[0].Reference,addCounter.Reference))&&
               C(receiver,"getLayer","()"+layerValue).Reference is {} layer)
                TrackRaidMoveEffect(receiver,layer);
            return JHostResult.Schedule(new JFrame(assign,receiver,args));
        });
        var assignLayer=g.Rt.Program.Classes[effect].Methods["setLayer"+layerSignature];
        g.Rt.Bind(effect,"setLayer",layerSignature,(_,receiver,args)=>{
            var mode=C(receiver,"getMode","()"+typeValue);
            if(args[0].Reference is {} layer&&(ReferenceEquals(mode.Reference,moved.Reference)||ReferenceEquals(mode.Reference,addCounter.Reference)))
                TrackRaidMoveEffect(receiver,layer);
            return JHostResult.Schedule(new JFrame(assignLayer,receiver,args));
        });
    }

    void TrackRaidMoveEffect(JValue effect,JObject layer)
    {
        seenRaidMoveLayers.Add(layer);
        if(g.Rt.InspectEnumName(JValue.R(layer))=="Other"||effect.Reference is not {} objectEffect||
           trackedRaidMoveEffects.TryGetValue(objectEffect,out _))return;
        trackedRaidMoveEffects.Add(objectEffect,RaidMoveEffectMarker);
        raidMoveEffects.Add(new WeakReference<JObject>(objectEffect));
    }
    static readonly string[] PrintedLandManaParameters = { "AB", "Cost", "Produced", "Secondary", "SpellDescription" };

    void BindRaidManaLookups()
    {
        const string players="forge/game/player/PlayerCollection", stringType="Ljava/lang/String;";
        BindManaReplacementEvents();
        BindRaidDamageReplacementScan();
        BindRaidDamageDefenderCollections();
        const string card="forge/game/card/Card", canTap="(Z)Z";
        var originalCanTap=g.Rt.Program.Classes[card].Methods["canTap"+canTap];
        g.Rt.Bind(card,"canTap",canTap,(_,receiver,args)=>{
            // During legal-action discovery Forge asks about tapping once per
            // ability, including abilities it will subsequently reject by zone.
            // The same unchanged priority window needs only one source scan.
            if(checkingActions){
                if(B(receiver,"isTapped"))return JHostResult.Complete(JValue.I(0));
                if((QuoteManaReplacements()&ManaReplacements.TapProhibition)==0)
                    return JHostResult.Complete(JValue.I(1));
            }
            return JHostResult.Schedule(new JFrame(originalCanTap,receiver,args));
        });
        const string play="forge/game/player/PlaySpellAbility", ensure="("+SpellObject+")V";
        var describe=g.Rt.Program.Classes[play].Methods["ensureAbilityHasDescription"+ensure];
        g.Rt.Bind(play,"ensureAbilityHasDescription",ensure,(_,receiver,args)=>{
            var sa=args[0];
            if(!IsPrintedLandMana(sa))return JHostResult.Schedule(new JFrame(describe,receiver,args));
            // A root Mana effect's description always starts with the card and a dash.
            // Keep the same dynamic evaluations but omit rendering a string just to test isBlank().
            S("forge/game/ability/SpellAbilityEffect","getDefinedPlayersOrTargeted","("+SpellObject+")L"+players+";",sa);
            S("forge/game/GameActionUtil","generatedMana","("+SpellObject+")"+stringType,sa);
            return JHostResult.Complete();
        });
    }

    void BindRaidDamageDefenderCollections()
    {
        const string combat="forge/game/combat/Combat";
        const string collection="Lforge/game/card/CardCollection;";
        var method=g.Rt.Program.Classes[combat].Methods["getDefendersCreatures()"+collection];
        g.Rt.Bind(combat,"getDefendersCreatures","()"+collection,(_,receiver,args)=>{
            if(archenemyRoster==null)return JHostResult.Schedule(new JFrame(method,receiver,args));
            var defenders=new HashSet<JObject>();
            var result=g.New("forge/game/card/CardCollection","()V");
            foreach(var attacker in Items(C(receiver,"getAttackers","()"+collection))){
                var defender=C(receiver,"getDefenderPlayerByAttacker","("+BotCard+")"+BotPlayer,attacker);
                if(defender.Reference is {} player&&defenders.Add(player))
                    C(result,"addAll","(Ljava/util/Collection;)Z",C(defender,"getCreaturesInPlay","()"+collection));
            }
            return JHostResult.Complete(result);
        });
    }

    int skippedDamageReplacementBatches;
    int indexedDamageReplacementQueries;
    JMethod? combatDamageCollector;
    JValue combatDamageTable;
    readonly List<(JValue Effect,JValue Zone)> damageReplacementSources=new();
    readonly Dictionary<JObject,bool> combatDamagePrevention=new();

    void BindRaidDamageReplacementScan()
    {
        const string owner="forge/game/replacement/ReplacementHandler";
        const string name="getPossibleReplaceDamageList";
        const string signature="(Lforge/game/player/PlayerCollection;ZLforge/game/card/CardDamageTable;"+SpellObject+")V";
        var original=g.Rt.Program.Classes[owner].Methods[name+signature];
        if(original.Id!=9033||original.MaxLocals!=20)return;
        combatDamageCollector=original;
        var damage=g.Enum("forge/game/replacement/ReplacementType","DamageDone");
        var other=g.Enum("forge/game/replacement/ReplacementLayer","Other");
        g.Rt.Bind(owner,name,signature,(rt,receiver,args)=>{
            combatDamageTable=default;
            damageReplacementSources.Clear();
            combatDamagePrevention.Clear();
            if(archenemyRoster!=null&&args[1].Int!=0&&!checkingActions&&
               ReferenceEquals(rt.GetField(receiver,owner,"game","Lforge/game/Game;").Reference,g.Game.Reference)){
                CollectDamageSources();
                if(damageReplacementSources.Count==0){
                    // The per-player map stays empty for APNAP processing.
                    skippedDamageReplacementBatches++;
                    return JHostResult.Complete();
                }
                combatDamageTable=args[2];
            }
            return JHostResult.Schedule(new JFrame(original,receiver,args));
        });

        const string card="forge/game/card/Card";
        var prevention=g.Rt.Program.Classes[card].Methods["canDamagePrevented(Z)Z"];
        g.Rt.Bind(card,"canDamagePrevented","(Z)Z",(rt,receiver,args)=>{
            if(combatDamageTable.Reference==null||!rt.TryGetCallerLocal(original,191,3,out var table)||
               !ReferenceEquals(table.Reference,combatDamageTable.Reference)||receiver.Reference is not {} source)
                return JHostResult.Schedule(new JFrame(prevention,receiver,args));
            if(!combatDamagePrevention.TryGetValue(source,out bool canPrevent)){
                canPrevent=S("forge/game/staticability/StaticAbilityCantPreventDamage","cantPreventDamage","("+BotCard+"Z)Z",
                    receiver,args[0]).Int==0;
                combatDamagePrevention.Add(source,canPrevent);
            }
            return JHostResult.Complete(JValue.I(canPrevent?1:0));
        });

        void CollectDamageSources()
        {
            // Non-move replacement searches use the actual zones, never the
            // previous battlefield. Include lazy shield and keyword replacements.
            foreach(var card in Items(C(g.Game,"getCardsInGame","()Lforge/game/card/CardCollectionView;"))){
                if(g.Rt.IsPlainCardWithoutReplacements(card))continue;
                foreach(var effect in Items(C(card,"getReplacementEffects","()Lforge/util/collect/FCollectionView;"))){
                    if(ReferenceEquals(C(effect,"getMode","()Lforge/game/replacement/ReplacementType;").Reference,damage.Reference)&&
                       ReferenceEquals(C(effect,"getLayer","()Lforge/game/replacement/ReplacementLayer;").Reference,other.Reference)){
                        var zone=C(g.Game,"getZoneOf","("+BotCard+")Lforge/game/zone/Zone;",card);
                        if(C(effect,"zonesCheck","(Lforge/game/zone/Zone;)Z",zone).Int!=0)
                            damageReplacementSources.Add((effect,zone));
                    }
                }
            }
        }
    }

    bool TryCollectCombatDamageReplacements(JValue handler,JValue[] args,out JValue result)
    {
        result=default;
        var rt=g.Rt;
        if(combatDamageCollector is not {} collector||combatDamageTable.Reference==null||
           !rt.TryGetCallerLocal(collector,319,3,out var current)||!ReferenceEquals(current.Reference,combatDamageTable.Reference)||
           rt.InspectEnumName(args[0])!="DamageDone"||rt.InspectEnumName(args[2])!="Other")return false;
        result=rt.ListOf(Array.Empty<JValue>());
        foreach(var (effect,zone) in damageReplacementSources)
            if(C(handler,"collectReplacer","(Lforge/game/replacement/ReplacementEffect;Lforge/game/replacement/ReplacementType;"+
                 "Ljava/util/Map;Lforge/game/replacement/ReplacementLayer;Lforge/game/zone/Zone;Ljava/util/List;)Z",
                 effect,args[0],args[1],args[2],zone,result).Int==0)break;
        indexedDamageReplacementQueries++;
        return true;
    }

    void BindManaReplacementEvents()
    {
        TrackRaidReplacements();
        const string owner="forge/game/replacement/ReplacementHandler", resultType="forge/game/replacement/ReplacementResult";
        const string descriptor="(Lforge/game/replacement/ReplacementType;Ljava/util/Map;)L"+resultType+";";
        var run=g.Rt.Program.Classes[owner].Methods["run"+descriptor];
        g.Rt.Bind(owner,"run",descriptor,(rt,receiver,args)=>{
            if(args[0].Reference is {} registered&&unseenRaidReplacements.Contains(registered))
                return JHostResult.Complete(g.Enum(resultType,"NotReplaced"));
            if(rt.InspectEnumName(args[0])=="Moved"&&args[1].Reference!=null&&
               (CanSkipRaidEntryReplacements(args[1])||CanSkipRaidHistoricalMove(args[1])))
                return JHostResult.Complete(g.Enum(resultType,"NotReplaced"));
            var mode=rt.InspectEnumName(args[0]) switch{
                "Tap"=>ManaReplacements.Tap,
                "ProduceMana"=>ManaReplacements.Production,
                _=>ManaReplacements.None
            };
            if(mode!=ManaReplacements.None&&args[1].Reference!=null){
                // These two events normally use live cards. A last-known battlefield may
                // contain replacement effects no longer present, so let Forge inspect it.
                var previous=C(args[1],"get","(Ljava/lang/Object;)Ljava/lang/Object;",g.Enum("forge/game/ability/AbilityKey","LastStateBattlefield"));
                if(previous.Reference==null&&(FindManaReplacements()&mode)==0)
                    return JHostResult.Complete(g.Enum(resultType,"NotReplaced"));
            }
            return JHostResult.Schedule(new JFrame(run,receiver,args));
        });
    }

    bool IsPrintedLandMana(JValue ability)
    {
        if(ability.Reference?.ClassName!="forge/game/ability/AbilityApiBased"||!B(ability,"isIntrinsic")||
           g.Rt.InspectEnumName(C(ability,"getApi","()Lforge/game/ability/ApiType;"))!="Mana"||
           C(ability,"getSubAbility","()Lforge/game/spellability/AbilitySub;").Reference!=null)return false;
        var card=C(ability,"getHostCard","()Lforge/game/card/Card;");
        if(!B(card,"isBasicLand")||B(card,"hasPromisedGift"))return false;
        var map=C(ability,"getMapParams","()Ljava/util/Map;");
        // The five parameters are exactly those of CardState.getLandManaForColor.
        return C(map,"size","()I").Int==PrintedLandManaParameters.Length&&PrintedLandManaParameters
            .All(key=>C(ability,"hasParam","(Ljava/lang/String;)Z",g.S(key)).Int!=0)
            &&OptionalText(C(ability,"getParam","(Ljava/lang/String;)Ljava/lang/String;",g.S("Produced"))) is "W" or "U" or "B" or "R" or "G" or "C";
    }
}
