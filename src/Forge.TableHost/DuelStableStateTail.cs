using System.Runtime.CompilerServices;
using Planeswalker.ForgeAot;

public sealed partial class HeadlessMatch
{
    readonly ConditionalWeakTable<JObject,object> stableStateTails = new();
    static readonly object StableStateMarker = new();
    int stableStateTailsReused;
    readonly HashSet<string> stableStateTailBlockers=new(StringComparer.Ordinal);
    readonly ConditionalWeakTable<JObject,object> stableMoveCounters=new();
    int stableMoveChecksReused;
    readonly ConditionalWeakTable<JObject,CascadeReturnBatch> cascadeReturnBatches=new();
    readonly ConditionalWeakTable<JObject,CascadeReturnBatch> reusedCascadeChecks=new();
    readonly ConditionalWeakTable<JObject,JObject> stablePermanentMoves=new();
    readonly ConditionalWeakTable<JObject,object> stableTokenResolutions=new();
    readonly ConditionalWeakTable<JObject,object> stableCounterMoves=new();
    readonly ConditionalWeakTable<JObject,StableStackMove> stableStackMoves=new();
    sealed record StableStackMove(JObject Card,JObject? Controller,JObject? Face,bool WasCast,long Revision);
    int neutralCascadeMoves;
    string? neutralCascadeFallback;
    bool passiveAutoPass, reusePriorityState, lastStateCheckConverged, priorityGraphCertified, sbaRanCommands;
    long priorityQuoteRevision=-2;
    int reusedPriorityChecks;
    int reusedManaPaymentChecks;
    int reusedPermanentResolutionChecks;
    int reusedTokenResolutionChecks;
    int reusedSubAbilityChecks;
    JObject? stableCounterResolution;
    long stableCounterRevision;
    int reusedCounterResolutionChecks;
    bool checkedResolutionTail;
    long resolvedStaticRevision=-1;
    int resolvedStaticTurn;
    JValue resolvedStaticPhase;
    int reusedResolutionStateChecks;
    int resolutionStaticArms,resolutionTailSnapshots;
    JObject? neutralChapterResolution;
    int reusedChapterChecks;

    void BindStableStateTail()
    {
        const string action="forge/game/GameAction";
        const string descriptor="(ZLjava/util/Set;Lforge/game/card/CardCollectionView;)V";
        var methods=g.Rt.Program.Classes[action].Methods;
        var state=methods["checkStateEffects(ZLjava/util/Set;)Z"];
        var change=methods["changeZone(Lforge/game/zone/Zone;Lforge/game/zone/Zone;Lforge/game/card/Card;Ljava/lang/Integer;Lforge/game/spellability/SpellAbility;Ljava/util/Map;)Lforge/game/card/Card;"];
        if(state.Id!=2080||state.MaxLocals!=24)return;
        BindPassivePriorityPass();
        var original=methods["checkStaticAbilities"+descriptor];
        g.Rt.Bind(action,"checkStaticAbilities",descriptor,(rt,receiver,args)=>{
            if(CanReuseAlternateFacePreview(args))return JHostResult.Complete();
            if(archenemyRoster!=null&&!checkingActions&&args[1].Reference is {} affected&&args[0].Int==0){
                if(rt.TryGetCallerLocal(state,1696,4,out var performed)){
                    lastStateCheckConverged=performed.Int==0;
                    priorityGraphCertified=false;
                }
                if(rt.TryGetCallerLocal(state,91,8,out var iteration)&&iteration.Int==0){
                    stableStateTails.Remove(affected);
                    var previous=raidCascadeProofFailure;
                    raidCascadeProofFailure=null;
                    bool sameResolution=resolvedStaticRevision>=0&&resolvedStaticRevision==rt.StaticSourceRevision&&
                        resolvedStaticTurn==C(g.Phase,"getTurn","()I").Int&&ReferenceEquals(resolvedStaticPhase.Reference,
                            C(g.Phase,"getPhase","()Lforge/game/phase/PhaseType;").Reference)&&CanReusePriorityState(requireUnfrozen:false);
                    resolvedStaticRevision=-1;
                    bool ready=!B(receiver,"isCheckingStaticAbilitiesOnHold");
                    if(ready&&CanReuseStateTail()&&
                       (sameResolution||ProveCascadeOnlyStack(entryPreview:true,stableStateTail:true))){
                        stableStateTails.Add(affected,StableStateMarker);
                    }else stableStateTailBlockers.Add(raidCascadeProofFailure??"state check context");
                    if(ready&&sameResolution){
                        RunStableStaticTriggers(sendStats:false,changed:args[1]);
                        reusedResolutionStateChecks++;
                        raidCascadeProofFailure=previous;
                        return JHostResult.Complete();
                    }
                    raidCascadeProofFailure=previous;
                }else if(rt.TryGetCallerLocal(state,1696,4,out var performedSba)&&
                        stableStateTails.Remove(affected)&&performedSba.Int==0){
                    // A trigger reset still needs both events. The signed
                    // continuous effects depend only on unchanged live cards.
                    RunStableStaticTriggers(sendStats:false);
                    priorityGraphCertified=true;
                    stableStateTailsReused++;
                    return JHostResult.Complete();
                }
            }
            return JHostResult.Schedule(new JFrame(original,receiver,args));
        });
        if(change.Id!=2038||change.MaxLocals!=24)return;
        var stackMethods=g.Rt.Program.Classes["forge/game/zone/MagicStack"].Methods;
        var add=stackMethods[
            "add(Lforge/game/spellability/SpellAbility;Lforge/game/spellability/SpellAbilityStackInstance;I)V"];
        var resolve=stackMethods["resolveStack()V"];
        bool pinnedResolution=resolve.Id==11062&&resolve.MaxLocals==5;
        if(pinnedResolution)BindResolutionStateReuse(resolve);
        var sub=g.Rt.Program.Classes["forge/game/ability/AbilityUtils"].Methods[
            "resolveSubAbilities(Lforge/game/spellability/SpellAbility;Lforge/game/Game;)V"];
        var withEvents=methods["checkStaticAbilities()V"];
        g.Rt.Bind(action,"checkStaticAbilities","()V",(rt,receiver,args)=>{
            if(archenemyRoster!=null&&!checkingActions&&
               g.Rt.InspectEnumName(C(g.Game,"getAge","()Lforge/game/GameStage;"))=="Play"){
                if(pinnedResolution&&rt.TryGetCallerLocal(resolve,316,1,out var resolved)){
                    bool remainsOffStack=!B(resolved,"isSpell")||
                        B(C(resolved,"getHostCard","()"+BotCard),"isInPlay");
                    checkedResolutionTail=remainsOffStack&&!B(receiver,"isCheckingStaticAbilitiesOnHold")&&
                        !B(g.Game,"isGameOver")&&ProveCascadeOnlyStack(entryPreview:true,stableStateTail:true);
                    if(checkedResolutionTail)resolutionStaticArms++;
                    if(stableCounterResolution!=null&&ReferenceEquals(stableCounterResolution,resolved.Reference)){
                        stableCounterResolution=null;
                        if(stableCounterRevision==rt.StaticSourceRevision&&rt.TryGetCallerLocal(resolve,316,3,out var missed)&&
                           missed.Int==0&&B(g.Stack,"isFrozen")&&!B(receiver,"isCheckingStaticAbilitiesOnHold")&&!B(g.Game,"isGameOver")){
                            RunStableStaticTriggers(sendStats:true);
                            reusedCounterResolutionChecks++;
                            return JHostResult.Complete();
                        }
                    }
                    if(neutralChapterResolution!=null&&ReferenceEquals(neutralChapterResolution,resolved.Reference)){
                        neutralChapterResolution=null;
                        if(checkedResolutionTail){
                            RunStableStaticTriggers(sendStats:true);
                            reusedChapterChecks++;
                            return JHostResult.Complete();
                        }
                    }
                }
                if(sub.Id==2841&&sub.MaxLocals==5&&rt.TryGetCallerLocal(sub,24,0,out var parent)&&
                   parent.Reference is {} step&&!B(receiver,"isCheckingStaticAbilitiesOnHold")&&!B(g.Game,"isGameOver")&&
                   (stableCounterMoves.Remove(step)&&B(g.Stack,"isFrozen")||
                    cascadeReturnBatches.TryGetValue(step,out var cleanup)&&cleanup.FinalRevision==rt.StaticSourceRevision&&
                    cleanup.FinalRevision>=0&&CanReuseCascadeCleanup(parent))){
                    // The preceding zone operation already updated the signed
                    // effects. The standard subsequent trigger reset still runs.
                    RunStableStaticTriggers(sendStats:true);
                    reusedSubAbilityChecks++;
                    return JHostResult.Complete();
                }
                if(pinnedResolution&&rt.TryGetCallerLocal(resolve,316,1,out var resolving)&&
                   resolving.Reference is {} spell&&stablePermanentMoves.TryGetValue(spell,out var resolvedCard)){
                    stablePermanentMoves.Remove(spell);
                    if(rt.TryGetCallerLocal(resolve,316,3,out var fizzled)&&fizzled.Int==0&&
                       ReferenceEquals(C(resolving,"getHostCard","()"+BotCard).Reference,resolvedCard)&&
                       B(g.Stack,"isFrozen")&&!B(receiver,"isCheckingStaticAbilitiesOnHold")&&!B(g.Game,"isGameOver")){
                        // Only the queued zone and resolution triggers remain.
                        // The permanent's own continuous inputs were checked on entry.
                        RunStableStaticTriggers(sendStats:true);
                        reusedPermanentResolutionChecks++;
                        return JHostResult.Complete();
                    }
                }
                if(pinnedResolution&&rt.TryGetCallerLocal(resolve,316,1,out var resolvingToken)&&
                   resolvingToken.Reference is {} tokenRoot&&stableTokenResolutions.Remove(tokenRoot)&&
                   rt.TryGetCallerLocal(resolve,316,3,out var tokenFizzled)&&tokenFizzled.Int==0&&
                   B(g.Stack,"isFrozen")&&!B(receiver,"isCheckingStaticAbilitiesOnHold")&&!B(g.Game,"isGameOver")){
                    RunStableStaticTriggers(sendStats:true);
                    reusedTokenResolutionChecks++;
                    return JHostResult.Complete();
                }
                if(add.Id==11045&&add.MaxLocals==16&&manaPaymentCheck is {} payment&&
                   rt.TryGetCallerLocal(add,147,1,out var activating)&&ReferenceEquals(payment.Ability,activating.Reference)&&
                   !B(receiver,"isCheckingStaticAbilitiesOnHold")&&!B(g.Game,"isGameOver")){
                    payment.RanStatic=true;
                    if(payment.Reuse){
                        RunStableStaticTriggers(sendStats:true);
                        reusedManaPaymentChecks++;
                        return JHostResult.Complete();
                    }
                }
                if(rt.TryGetCallerLocal(change,2908,17,out var before)&&before.Reference is {} counterTable){
                    if(C(g.Stack,"getResolvingAbility","()"+SpellObject).Reference is {} active)
                        stableTokenResolutions.Remove(active);
                    stableMoveCounters.Remove(counterTable);
                    reusedCascadeChecks.Remove(counterTable);
                    if(!B(receiver,"isCheckingStaticAbilitiesOnHold")&&!B(g.Game,"isGameOver")&&B(before,"isEmpty")){
                        stableMoveCounters.Add(counterTable,StableStateMarker);
                        var batch=CurrentCascadeReturn(change,2908);
                        if(batch is { RulesStable:true,VerifiedCard:>=0 }&&
                           rt.TryGetCallerLocal(change,2908,14,out var moved)&&
                           C(moved,"getId","()I").Int==batch.VerifiedCard&&HasNoMoveStaticEffects(moved)){
                            batch.VerifiedCard=-1;
                            reusedCascadeChecks.Add(counterTable,batch);
                            RunStableStaticTriggers(sendStats:true);
                            neutralCascadeMoves++;
                            return JHostResult.Complete();
                        }
                        if(batch!=null){batch.RulesStable=false;batch.VerifiedCard=-1;batch.FinalRevision=-1;}
                    }
                }else if(rt.TryGetCallerLocal(change,2963,17,out var after)&&after.Reference is {} seen&&
                        stableMoveCounters.Remove(seen)&&B(after,"isEmpty")&&!B(receiver,"isCheckingStaticAbilitiesOnHold")&&
                        !B(g.Game,"isGameOver")){
                    var previous=raidCascadeProofFailure;
                    raidCascadeProofFailure=null;
                    bool reused=reusedCascadeChecks.Remove(seen);
                    var batch=CurrentCascadeReturn(change,2963);
                    bool stable=reused||ProveCascadeOnlyStack(entryPreview:true,stableStateTail:true,neutralHandFace:batch!=null);
                    if(batch!=null)batch.RulesStable=stable;
                    if(!stable)stableStateTailBlockers.Add(raidCascadeProofFailure??"zone change context");
                    raidCascadeProofFailure=previous;
                    if(stable){
                        RunStableStaticTriggers(sendStats:true);
                        stableMoveChecksReused++;
                        if(batch!=null&&CanReuseCascadeCleanupForBoard())batch.FinalRevision=rt.StaticSourceRevision;
                        if(pinnedResolution&&rt.TryGetCallerLocal(change,2963,5,out var cause)&&
                           rt.TryGetCallerLocal(change,2963,14,out var entered)&&rt.TryGetCallerLocal(change,2963,1,out var origin)){
                            RecordStablePermanentMove(cause,entered,origin);
                            RecordStableStackMove(cause,entered);
                            RecordStableTokenResolution(cause,entered);
                            RecordStableCounterMove(cause,entered,origin);
                        }
                        return JHostResult.Complete();
                    }
                }
            }
            return JHostResult.Schedule(new JFrame(withEvents,receiver,args));
        });
    }

    void BindResolutionStateReuse(JMethod resolve)
    {
        const string game="forge/game/Game", handler="forge/game/trigger/TriggerHandler";
        const string single="(Lforge/game/trigger/Trigger;Lforge/game/trigger/TriggerWaiting;"+BotPlayer+")V";
        var trigger=g.Rt.Program.Classes[handler].Methods["runSingleTrigger"+single];
        var snapshot=g.Rt.Program.Classes[game].Methods["copyLastState()V"];
        var priority=g.Rt.Program.Classes["forge/game/phase/PhaseHandler"].Methods["mainLoopStep()V"];
        if(trigger.Id!=10539)return;
        var finishSnapshot=new JMethod(snapshot.Id,snapshot.Owner,snapshot.Name,snapshot.Descriptor,
            snapshot.Access,snapshot.MaxLocals,snapshot.MaxStack,snapshot.Handlers,(rt,frame)=>{
                var next=snapshot.Body!(rt,frame);
                if(next.Kind==JStepKind.Return){
                    resolvedStaticRevision=rt.StaticSourceRevision;
                    resolvedStaticTurn=C(g.Phase,"getTurn","()I").Int;
                    resolvedStaticPhase=C(g.Phase,"getPhase","()Lforge/game/phase/PhaseType;");
                    resolutionTailSnapshots++;
                }
                return next;
            });
        g.Rt.Bind(handler,"runSingleTrigger",single,(_,receiver,args)=>{
            checkedResolutionTail=false;
            resolvedStaticRevision=-1;
            neutralChapterResolution=null;
            stableCounterResolution=null;
            return JHostResult.Schedule(new JFrame(trigger,receiver,args));
        });
        g.Rt.Bind("forge/game/zone/MagicStack","resolveStack","()V",(rt,receiver,args)=>{
            neutralChapterResolution=null;
            stableCounterResolution=null;
            if(archenemyRoster!=null&&priority.Id==7913&&priority.MaxLocals==11&&
               rt.TryGetCallerLocal(priority,588,0,out _)&&!sbaRanCommands&&CanReusePriorityState()){
                var ability=C(receiver,"peekAbility","()"+SpellObject);
                if(IsNeutralChapterGrant(ability)&&ProveCascadeOnlyStack(entryPreview:true,stableStateTail:true))
                    neutralChapterResolution=ability.Reference;
            }
            return JHostResult.Schedule(new JFrame(resolve,receiver,args));
        });
        g.Rt.Bind(game,"copyLastState","()V",(rt,receiver,args)=>{
            if(!checkedResolutionTail||!rt.TryGetCallerLocal(resolve,329,1,out _))
                return JHostResult.Schedule(new JFrame(snapshot,receiver,args));
            checkedResolutionTail=false;
            return JHostResult.Schedule(new JFrame(CanReusePriorityState()?finishSnapshot:snapshot,receiver,args));
        });
    }

    bool IsNeutralChapterGrant(JValue wrapper)
    {
        const string wrapped="forge/game/trigger/WrappedAbility";
        if(wrapper.Reference?.ClassName!=wrapped||!B(wrapper,"isChapter")||
           C(wrapper,"getControlledByPlayer","()Lorg/apache/commons/lang3/tuple/Pair;").Reference!=null||
           g.Rt.GetField(wrapper,wrapped,"decider",BotPlayer).Reference!=null)return false;
        var chapter=C(wrapper,"getWrappedAbility","()"+SpellObject);
        var source=C(chapter,"getHostCard","()"+BotCard);
        if(!B(source,"isInPlay")||B(source,"isCreature")||B(chapter,"usesTargeting")||
           g.Rt.InspectEnumName(C(chapter,"getApi","()Lforge/game/ability/ApiType;"))!="Animate"||
           C(chapter,"getSubAbility","()Lforge/game/spellability/AbilitySub;").Reference!=null)return false;
        var script=g.Rt.MapItems(C(chapter,"getMapParams","()Ljava/util/Map;")).ToArray();
        if(!script.Any(row=>OptionalText(row.Key)=="Duration"&&OptionalText(row.Value)=="Permanent")||
           !script.Any(row=>OptionalText(row.Key)=="Defined"&&OptionalText(row.Value)=="Self")||
           script.Any(row=>OptionalText(row.Key) is not ("DB" or "Defined" or "Abilities" or "Duration" or "SpellDescription")))
            return false;
        string granted=OptionalText(C(chapter,"getParam","(Ljava/lang/String;)Ljava/lang/String;",g.S("Abilities")));
        if(granted.Length==0||granted.Contains(','))return false;
        string definition=OptionalText(S("forge/game/ability/AbilityUtils","getSVar",
            "(Lforge/game/CardTraitBase;Ljava/lang/String;)Ljava/lang/String;",chapter,g.S(granted)));
        return definition.StartsWith("AB$ Mana |",StringComparison.Ordinal)||
            definition.StartsWith("AB$ Token |",StringComparison.Ordinal);
    }


    void RecordStableCounterMove(JValue cause,JValue entered,JValue origin)
    {
        if(cause.Reference is not { ClassName:"forge/game/ability/SpellApiBased" } spell||
           origin.Reference==null||g.Rt.InspectEnumName(C(origin,"getZoneType","()L"+RaidPreviewZone+";"))!="Stack"||
           C(entered,"isInZone","(L"+RaidPreviewZone+";)Z",g.Enum(RaidPreviewZone,"Graveyard")).Int==0||
           !B(g.Stack,"isFrozen"))return;
        var handler=C(g.Game,"getTriggerHandler","()Lforge/game/trigger/TriggerHandler;");
        if(C(handler,"getWaitingTriggerCount","()I").Int>=9984)return;
        if(IsCounterTokenSpell(cause)){
            stableCounterMoves.Remove(spell);
            stableCounterMoves.Add(spell,StableStateMarker);
        }else if(g.Rt.StaticSourceRevision>=0&&
            ReferenceEquals(C(g.Stack,"getResolvingAbility","()"+SpellObject).Reference,spell)&&
            g.Rt.InspectEnumName(C(cause,"getApi","()Lforge/game/ability/ApiType;"))=="Counter"&&
            C(cause,"getControlledByPlayer","()Lorg/apache/commons/lang3/tuple/Pair;").Reference==null&&
            C(cause,"getSubAbility","()Lforge/game/spellability/AbilitySub;").Reference==null&&
            !B(cause,"isCopied")&&Items(C(cause,"getTargets","()Lforge/game/spellability/TargetChoices;")).Length==1&&
            g.Rt.MapItems(C(cause,"getMapParams","()Ljava/util/Map;")).All(row=>OptionalText(row.Key) is
                "SP" or "TargetType" or "TgtPrompt" or "ValidTgts" or "SpellDescription" or "StackDescription")){
            // After this single target moved and the signed layers were applied,
            // Countered/zone/resolved triggers remain queued on the frozen stack.
            stableCounterResolution=spell;
            stableCounterRevision=g.Rt.StaticSourceRevision;
        }
    }

    bool IsCounterTokenSpell(JValue root) =>
        g.Rt.InspectEnumName(C(root,"getApi","()Lforge/game/ability/ApiType;"))=="Counter"&&
        g.Rt.MapItems(C(root,"getMapParams","()Ljava/util/Map;")).All(row=>OptionalText(row.Key) is
            "SP" or "TargetType" or "TgtPrompt" or "ValidTgts" or "SubAbility" or "SpellDescription" or "StackDescription")&&
        OptionalText(C(root,"getParam","(Ljava/lang/String;)Ljava/lang/String;",g.S("SubAbility")))=="DBToken";

    bool CanReuseCascadeCleanup(JValue parent)
    {
        var after=C(parent,"getSubAbility","()Lforge/game/spellability/AbilitySub;");
        if(after.Reference==null||C(after,"getSubAbility","()Lforge/game/spellability/AbilitySub;").Reference!=null)return false;
        var parameters=g.Rt.MapItems(C(after,"getMapParams","()Ljava/util/Map;")).ToArray();
        return parameters.Length==3&&parameters.All(row=>OptionalText(row.Key) switch {
            "DB"=>OptionalText(row.Value)=="Cleanup",
            "ClearRemembered" or "ClearImprinted"=>OptionalText(row.Value)=="True",
            _=>false
        });
    }

    bool CanReuseCascadeCleanupForBoard()
    {
        const string handlerType="forge/game/trigger/TriggerHandler";
        var handler=C(g.Game,"getTriggerHandler","()L"+handlerType+";");
        if(C(handler,"getWaitingTriggerCount","()I").Int>=9984)return false;
        if(B(g.Stack,"isFrozen"))return true;
        foreach(string list in new[]{"activeTriggers","delayedTriggers"})
            foreach(var trigger in Items(g.Rt.GetField(handler,handlerType,list,"Ljava/util/List;")))
                if(g.Rt.InspectEnumName(C(trigger,"getMode","()Lforge/game/trigger/TriggerType;")) is
                   "ChangesZoneAll" or "TokenCreatedOnce")return false;
        return true;
    }

    void RecordStableTokenResolution(JValue cause,JValue entered)
    {
        if(cause.Reference is not { ClassName:"forge/game/spellability/AbilitySub" }||
           !B(entered,"isToken")||!B(entered,"isInPlay")||!B(g.Stack,"isFrozen")||
           C(cause,"getSubAbility","()Lforge/game/spellability/AbilitySub;").Reference!=null||
           g.Rt.InspectEnumName(C(cause,"getApi","()Lforge/game/ability/ApiType;"))!="Token"||
           !HasNoMoveStaticEffects(entered))return;
        var root=C(cause,"getRootAbility","()"+SpellObject);
        if(root.Reference is not { ClassName:"forge/game/ability/SpellApiBased" } spell||
           !ReferenceEquals(spell,C(g.Stack,"getResolvingAbility","()"+SpellObject).Reference)||
           !ReferenceEquals(cause.Reference,C(root,"getSubAbility","()Lforge/game/spellability/AbilitySub;").Reference)||
           C(root,"getControlledByPlayer","()Lorg/apache/commons/lang3/tuple/Pair;").Reference!=null||
           !IsCounterTokenSpell(root))return;
        if(
           !g.Rt.MapItems(C(cause,"getMapParams","()Ljava/util/Map;")).All(row=>OptionalText(row.Key) switch {
                "DB"=>OptionalText(row.Value)=="Token",
                "TokenOwner"=>OptionalText(row.Value)=="TargetedController",
                "TokenScript"=>!OptionalText(row.Value).Contains(','),
                _=>false
           }))return;
        var handler=C(g.Game,"getTriggerHandler","()Lforge/game/trigger/TriggerHandler;");
        if(C(handler,"getWaitingTriggerCount","()I").Int>=9984)return;
        stableTokenResolutions.Remove(spell);
        stableTokenResolutions.Add(spell,StableStateMarker);
    }

    void RecordStableStackMove(JValue cause,JValue entered)
    {
        if(cause.Reference is not {} spell||entered.Reference is not {} card||!B(cause,"isSpell")||
           C(entered,"isInZone","(L"+RaidPreviewZone+";)Z",g.Enum(RaidPreviewZone,"Stack")).Int==0||
           g.Rt.StaticSourceRevision<0)return;
        var handler=C(g.Game,"getTriggerHandler","()Lforge/game/trigger/TriggerHandler;");
        if(C(handler,"getWaitingTriggerCount","()I").Int>=9995)return;
        stableStackMoves.Remove(spell);
        stableStackMoves.Add(spell,new StableStackMove(card,C(entered,"getController","()"+BotPlayer).Reference,
            C(entered,"getCurrentState","()"+RaidPreviewCardState).Reference,B(entered,"wasCast"),g.Rt.StaticSourceRevision));
    }

    void RecordStablePermanentMove(JValue cause,JValue entered,JValue origin)
    {
        if(cause.Reference is not { ClassName:"forge/game/spellability/SpellPermanent" } spell||
           entered.Reference is not {} permanent||origin.Reference==null||!B(entered,"isInPlay")||
           !B(g.Stack,"isFrozen")||g.Rt.InspectEnumName(C(origin,"getZoneType","()L"+RaidPreviewZone+";"))!="Stack"||
           C(cause,"getControlledByPlayer","()Lorg/apache/commons/lang3/tuple/Pair;").Reference!=null||
           C(cause,"getSubAbility","()Lforge/game/spellability/AbilitySub;").Reference!=null||
           B(cause,"isDash")||B(cause,"isBlitz")||B(cause,"isWarp")||B(cause,"isSneak")||!HasNoMoveStaticEffects(entered))return;
        var handler=C(g.Game,"getTriggerHandler","()Lforge/game/trigger/TriggerHandler;");
        if(C(handler,"getWaitingTriggerCount","()I").Int>=9984)return;
        stablePermanentMoves.Remove(spell);
        stablePermanentMoves.Add(spell,permanent);
    }

    sealed class CascadeReturnBatch
    {
        internal readonly JObject Table;
        internal int VerifiedCard=-1;
        internal bool RulesStable;
        internal long FinalRevision=-1;
        internal CascadeReturnBatch(JObject table)=>Table=table;
    }

    void RecordUnreplacedCascadeReturn(JValue parameters,JValue affected,string destination)
    {
        if(destination!="Library"||g.Rt.InspectEnumName(RaidEntryParameter(parameters,"Origin"))!="Exile")return;
        var handler=C(g.Game,"getTriggerHandler","()Lforge/game/trigger/TriggerHandler;");
        if(C(handler,"getWaitingTriggerCount","()I").Int>=9998){
            neutralCascadeFallback??="trigger queue limit";
            return;
        }
        if(!HasNoMoveStaticEffects(affected)){
            neutralCascadeFallback??="moved card has static effects: "+Name(affected);
            return;
        }
        var cause=RaidEntryParameter(parameters,"Cause");
        if(cause.Reference is not { ClassName:"forge/game/spellability/AbilitySub" } source||
           RaidEntryParameter(parameters,"InternalTriggerTable").Reference is not { } zoneTable){
            neutralCascadeFallback??="move lacks subability or shared batch";
            return;
        }
        if(!cascadeReturnBatches.TryGetValue(source,out var batch)||!ReferenceEquals(batch.Table,zoneTable)){
            var row=g.Rt.MapItems(C(cause,"getMapParams","()Ljava/util/Map;"));
            var script=row.ToDictionary(item=>g.Rt.StringValue(item.Key),item=>g.Rt.StringValue(item.Value),StringComparer.Ordinal);
            if(script.Count!=6||!Expected("DB","ChangeZoneAll")||!Expected("ChangeType","Card.IsRemembered,Card.IsImprinted")||
               !Expected("Origin","Exile")||!Expected("Destination","Library")||!Expected("RandomOrder","True")||
               !Expected("LibraryPosition","-1")){
                neutralCascadeFallback??=string.Join(",",script.Select(pair=>pair.Key+"="+pair.Value));
                return;
            }
            cascadeReturnBatches.Remove(source);
            cascadeReturnBatches.Add(source,batch=new CascadeReturnBatch(zoneTable));
            bool Expected(string key,string value)=>script.TryGetValue(key,out string current)&&current==value;
        }
        batch.VerifiedCard=C(affected,"getId","()I").Int;
    }

    bool HasNoMoveStaticEffects(JValue card)
    {
        if(g.Rt.IsPlainCardWithoutContinuousEffects(card))return true;
        if(card.Reference?.ClassName!="forge/game/card/Card"||B(card,"hasAlternateState")||B(card,"isFaceDown")||
           Items(C(card,"getStaticCommandList","()Ljava/util/List;")).Length!=0)return false;
        var mode=g.Enum("forge/game/staticability/StaticAbilityMode","Continuous");
        return Items(C(card,"getStaticAbilities",RaidPreviewCollection)).Concat(Items(C(card,"getHiddenStaticAbilities",RaidPreviewCollection)))
            .All(trait=>C(trait,"checkMode","(Lforge/game/staticability/StaticAbilityMode;)Z",mode).Int==0);
    }

    CascadeReturnBatch? CurrentCascadeReturn(JMethod move,int resume)
    {
        var rt=g.Rt;
        if(!rt.TryGetCallerLocal(move,resume,5,out var cause)||cause.Reference is not {} source||
           !cascadeReturnBatches.TryGetValue(source,out var batch)||!rt.TryGetCallerLocal(move,resume,6,out var parameters)||
           parameters.Reference==null||!ReferenceEquals(RaidEntryParameter(parameters,"InternalTriggerTable").Reference,batch.Table))return null;
        return batch;
    }

    void BindPassivePriorityPass()
    {
        const string phase="forge/game/phase/PhaseHandler", game="forge/game/Game";
        const string check="checkStateBasedEffects", descriptor="()Z", commands="runSBACheckedCommands";
        var rt=g.Rt;
        var methods=rt.Program.Classes[phase].Methods;
        var loop=methods["mainLoopStep()V"];
        var original=methods[check+descriptor];
        if(loop.Id!=7913||loop.MaxLocals!=11||original.Id!=7914)return;
        rt.UnresolvedPriorityPass=()=>{
            reusePriorityState=passiveAutoPass&&lastStateCheckConverged&&priorityGraphCertified&&!sbaRanCommands;
            passiveAutoPass=false;
        };
        var originalCommands=rt.Program.Classes[game].Methods[commands+"()V"];
        rt.Bind(game,commands,"()V",(_,receiver,args)=>{
            var queued=rt.GetField(receiver,game,"sbaCheckedCommandList","Ljava/util/List;");
            sbaRanCommands|=!B(queued,"isEmpty");
            return JHostResult.Schedule(new JFrame(originalCommands,receiver,args));
        });
        rt.Bind(phase,check,descriptor,(_,receiver,args)=>{
            bool allowed=reusePriorityState&&archenemyRoster!=null&&rt.TryGetCallerLocal(loop,15,0,out var currentPhase)&&
                ReferenceEquals(receiver.Reference,currentPhase.Reference);
            reusePriorityState=passiveAutoPass=false;
            sbaRanCommands=false;
            if(allowed&&CanReusePriorityState()){
                reusedPriorityChecks++;
                return JHostResult.Complete(JValue.I(0));
            }
            lastStateCheckConverged=priorityGraphCertified=false;
            return JHostResult.Schedule(new JFrame(original,receiver,args));
        });
    }

    bool CanReusePriorityState(bool requireUnfrozen=true)
    {
        if(B(g.Game,"isGameOver")||requireUnfrozen&&B(g.Stack,"isFrozen")||B(g.Stack,"hasSimultaneousStackEntries"))return false;
        const string type="forge/game/trigger/TriggerHandler";
        var handler=C(g.Game,"getTriggerHandler","()L"+type+";");
        return C(handler,"getWaitingTriggerCount","()I").Int==0;
    }

    void RunStableStaticTriggers(bool sendStats,JValue changed=default)
    {
        const string type="forge/game/trigger/TriggerType";
        var tracker=C(g.Game,"getTracker","()Lforge/trackable/Tracker;");
        var handler=C(g.Game,"getTriggerHandler","()Lforge/game/trigger/TriggerHandler;");
        var parameters=S("forge/game/ability/AbilityKey","newMap","()Ljava/util/EnumMap;");
        C(tracker,"freeze","()V");
        C(handler,"runTrigger","(L"+type+";Ljava/util/Map;Z)V",g.Enum(type,"Always"),parameters,JValue.I(0));
        C(handler,"runTrigger","(L"+type+";Ljava/util/Map;Z)V",g.Enum(type,"Immediate"),parameters,JValue.I(0));
        if(sendStats||changed.Reference!=null){
            const string effects="forge/game/StaticEffects";
            const string statsEvent="forge/game/event/GameEventCardStatsChanged";
            var affected=changed.Reference!=null?changed:S("com/google/common/collect/Sets","newHashSet","()Ljava/util/HashSet;");
            var current=C(g.Game,"getStaticEffects","()L"+effects+";");
            foreach(var effect in Items(C(current,"getEffects","()Ljava/lang/Iterable;")))
                C(affected,"addAll","(Ljava/util/Collection;)Z",C(effect,"getAffectedCards","()Lforge/game/card/CardCollectionView;"));
            if(sendStats&&!B(affected,"isEmpty")){
                var update=JValue.R(g.Rt.Allocate(statsEvent));
                g.Rt.InvokeSynchronous(statsEvent,"<init>","(Ljava/util/Collection;)V",update,new[]{affected},"invokespecial");
                C(g.Game,"fireEvent","(Lforge/game/event/Event;)V",update);
            }
        }
        C(tracker,"unfreeze","()V");
    }

    bool CanReuseStateTail()
    {
        foreach(var player in g.Players){
            if(g.Rt.GetField(player,"forge/game/player/Player","keywordEffect",BotCard).Reference!=null)return false;
            var command=C(player,"getCardsIn","(L"+RaidPreviewZone+";)Lforge/game/card/CardCollectionView;",g.Enum(RaidPreviewZone,"Command"));
            foreach(var card in Items(command)){
                var type=C(card,"getType","()Lforge/card/CardTypeView;");
                if(B(type,"isDungeon"))return false;
                // Forge only moves non-ongoing schemes during state-based actions.
                // Ongoing schemes keep all their ordinary triggered and static abilities.
                if(B(card,"isScheme")&&C(type,"hasSupertype","(Lforge/card/CardType$Supertype;)Z",
                    g.Enum("forge/card/CardType$Supertype","Ongoing")).Int==0)return false;
            }
        }
        return true;
    }

    bool IsStableStateStatic(JValue ability,Dictionary<string,string> script)
    {
        string? Get(string key)=>script.TryGetValue(key,out var value)?value:null;
        string? Var(string name)=>OptionalText(C(ability,"getSVar","(Ljava/lang/String;)Ljava/lang/String;",g.S(name)));
        bool Only(params string[] keys)=>script.Keys.All(key=>key is "Mode" or "Description"||keys.Contains(key));
        if(Get("AddKeyword") is { } keyword&&Only("AddKeyword","Affected","AffectedZone","EffectZone"))
            return (keyword,Get("Affected")) is ("Menace" or "Menace & Lifelink","Card.Horror+YouCtrl") or
                ("Trample","Creature.modified+YouCtrl") or ("Cascade","Card.YouCtrl+cmcGE6+wasCast");
        if(Get("AdjustLandPlays")=="1"&&Get("Affected")=="You"&&Only("AdjustLandPlays","Affected"))return true;
        if(Get("MayPlay")=="True"&&Get("Affected")=="Card.IsCommander+YouOwn"&&Get("AffectedZone")=="Command"&&
           Get("EffectZone")=="Command"&&Get("MayPlayIgnoreColor") is null or "True"&&
           Only("MayPlay","MayPlayIgnoreColor","Affected","AffectedZone","EffectZone"))return true;
        if(Get("MayPlay")=="True"&&Get("Affected")=="Land.YouOwn"&&Get("AffectedZone")=="Graveyard"&&
           Only("MayPlay","Affected","AffectedZone"))return true;
        if(Get("AffectedDefined")=="Self"&&Get("AddPower")=="X"&&Only("AffectedDefined","AddPower"))
            return Var("X")=="Count$Valid Artifact.YouCtrl";
        if(Get("CharacteristicDefining")=="True"&&Get("SetPower")=="ConsumingPT"&&Get("SetToughness")=="ConsumingPT"&&
           Only("CharacteristicDefining","SetPower","SetToughness"))return Var("ConsumingPT")=="Count$ValidGraveyard Card.OppOwn";
        if(Get("CharacteristicDefining")=="True"&&Get("SetPower")=="X"&&Only("CharacteristicDefining","SetPower"))
            return Var("X")=="Count$Valid Crab.YouCtrl,Ooze.YouCtrl,Horror.YouCtrl";
        if(Get("CharacteristicDefining")=="True"&&Get("SetColor")=="Colorless"&&Get("EffectZone")=="All"&&
           Get("Secondary")=="True"&&Only("CharacteristicDefining","SetColor","EffectZone","Secondary"))return true;
        if(Get("AffectedDefined")=="Self"&&Get("RemoveType")=="Creature"&&Get("CheckSVar")=="X"&&
           Get("SVarCompare")=="LT7"&&Only("AffectedDefined","RemoveType","CheckSVar","SVarCompare"))
            return Var("X")=="Count$DevotionDual.Blue.Black";
        return Get("Affected")=="Creature.YouCtrl"&&Get("AddAbility")=="PhenaxMill"&&Get("AddSVar")=="PhenaxToughness"&&
            Only("Affected","AddAbility","AddSVar")&&Var("PhenaxToughness")=="Count$CardToughness";
    }
}
