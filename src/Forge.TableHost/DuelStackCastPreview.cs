using Planeswalker.ForgeAot;
using System.Runtime.CompilerServices;

public sealed partial class HeadlessMatch
{
    const string RaidPreviewStatic = "forge/game/staticability/StaticAbility";
    const string RaidPreviewLayer = "forge/game/staticability/StaticAbilityLayer";
    const string RaidPreviewZone = "forge/game/zone/ZoneType";
    const string RaidPreviewCardState = "Lforge/game/card/CardState;";
    const string RaidPreviewCardFace = "Lforge/card/CardStateName;";
    const string RaidPreviewCollection = "()Lforge/util/collect/FCollectionView;";

    bool? raidCascadeOnlyStack;
    readonly HashSet<JObject> raidCascadeWorld = new();
    int raidCascadeSkippedPreviews;
    int raidCascadeUnprovenPreviews;
    string? raidCascadeProofFailure;
    readonly Dictionary<string,int> raidCascadeRejected = new(StringComparer.Ordinal);
    readonly ConditionalWeakTable<JObject,object> neutralAlternateFaces=new();
    static readonly object NeutralAlternateFace=new();
    int neutralFacePreviews;
    int reusedExtraKeywordChecks;
    int reusedFreeCastChecks;
    JMethod? raidAlternativeCosts,raidOptionalCosts;

    void BindRaidStackCastPreview()
    {
        BindStableStateTail();
        // This is the only generated caller of hasStaticAbilityAffectingZone:
        // GameActionUtil.getAlternativeCosts, ahead of its keyword spell preview.
        const string owner = "forge/game/GameAction", method = "hasStaticAbilityAffectingZone";
        const string descriptor = "(L" + RaidPreviewZone + ";L" + RaidPreviewLayer + ";)Z";
        var original = g.Rt.Program.Classes[owner].Methods[method + descriptor];
        var alternativeCosts = g.Rt.Program.Classes["forge/game/GameActionUtil"].Methods[
            "getAlternativeCosts(Lforge/game/spellability/SpellAbility;Lforge/game/player/Player;Z)Ljava/util/List;"];
        if(alternativeCosts.Id==2146&&alternativeCosts.MaxLocals==16){
            raidAlternativeCosts=alternativeCosts;
            var optionalCosts=g.Rt.Program.Classes["forge/game/GameActionUtil"].Methods[
                "getOptionalCostValues(Lforge/game/spellability/SpellAbility;)Ljava/util/List;"];
            if(optionalCosts.Id==2149&&optionalCosts.MaxLocals==14)raidOptionalCosts=optionalCosts;
            var extra=g.Rt.Program.Classes["forge/game/GameActionUtil"].Methods[
                "addExtraKeywordCost(Lforge/game/spellability/SpellAbility;)Lforge/game/spellability/SpellAbility;"];
            var add=g.Rt.Program.Classes["forge/game/zone/MagicStack"].Methods[
                "add(Lforge/game/spellability/SpellAbility;Lforge/game/spellability/SpellAbilityStackInstance;I)V"];
            const string restoreDescriptor="(Z)V";
            var restore=g.Rt.Program.Classes[owner].Methods["checkStaticAbilities"+restoreDescriptor];
            g.Rt.Bind(owner,"checkStaticAbilities",restoreDescriptor,(rt,receiver,args)=>{
                if(args[0].Int==0&&(rt.TryGetCallerLocal(alternativeCosts,1350,4,out var source)||
                   raidOptionalCosts is {} optional&&rt.TryGetCallerLocal(optional,1148,2,out source))&&
                   source.Reference is {} previous&&neutralAlternateFaces.Remove(previous))return JHostResult.Complete();
                if(args[0].Int==0&&extra.Id==2152&&extra.MaxLocals==17&&rt.TryGetCallerLocal(extra,49,0,out var casting)&&
                   casting.Reference is {} cast&&stableStackMoves.TryGetValue(cast,out var checkedMove)){
                    if(rt.TryGetCallerLocal(extra,49,2,out var host)&&ReferenceEquals(host.Reference,checkedMove.Card)&&
                       checkedMove.Revision==rt.StaticSourceRevision&&!B(receiver,"isCheckingStaticAbilitiesOnHold")&&!B(g.Game,"isGameOver")){
                        RunStableStaticTriggers(sendStats:false);
                        reusedExtraKeywordChecks++;
                        return JHostResult.Complete();
                    }
                    stableStackMoves.Remove(cast);
                }
                if(args[0].Int==0&&add.Id==11045&&add.MaxLocals==16&&rt.TryGetCallerLocal(add,785,1,out var added)&&
                   added.Reference is {} spell&&stableStackMoves.TryGetValue(spell,out var move)){
                    stableStackMoves.Remove(spell);
                    var host=C(added,"getHostCard","()"+BotCard);
                    if(move.Revision==rt.StaticSourceRevision&&ReferenceEquals(host.Reference,move.Card)&&
                       ReferenceEquals(C(host,"getCurrentState","()"+RaidPreviewCardState).Reference,move.Face)&&
                       ReferenceEquals(C(host,"getController","()"+BotPlayer).Reference,move.Controller)&&
                       B(host,"wasCast")==move.WasCast&&!B(receiver,"isCheckingStaticAbilitiesOnHold")&&!B(g.Game,"isGameOver")&&
                       !B(added,"isCopied")&&PaidNoCastCost(added)){
                        RunStableStaticTriggers(sendStats:false);
                        reusedFreeCastChecks++;
                        return JHostResult.Complete();
                    }
                }
                return JHostResult.Schedule(new JFrame(restore,receiver,args));
            });
        }
        g.Rt.Bind(owner,method,descriptor,(rt,receiver,args) => {
            if (rt.InspectEnumName(args[0]) == "Stack" && rt.InspectEnumName(args[1]) == "ABILITIES") {
                // The Forge translation stores the post-alternate-host card in local 4 and resumes
                // at 1103 after this call. A different Forge layout falls back to its original routine.
                string? failure = null;
                if(!checkingActions)failure="outside legal quote";
                else if(!rt.TryGetCallerLocal(alternativeCosts,1103,4,out var source))failure="different preview caller";
                else if(source.Reference is not { ClassName:"forge/game/card/Card" } card||
                        B(source,"isLKI")&&!neutralAlternateFaces.TryGetValue(card,out _))failure="alternate face or LKI";
                else if(!(raidCascadeOnlyStack??=ProveCascadeOnlyStack()))failure=raidCascadeProofFailure??"unverified static effects";
                else if(!raidCascadeWorld.Contains(card)&&!neutralAlternateFaces.TryGetValue(card,out _))failure="source outside live zones";
                else if(!HasNoExtrinsicKeywordSpell(source))failure="extrinsic spell keyword";
                if(failure==null){
                    raidCascadeSkippedPreviews++;
                    return JHostResult.Complete(JValue.I(0));
                }
                raidCascadeRejected.TryGetValue(failure,out int rejected);
                raidCascadeRejected[failure]=rejected+1;
                raidCascadeUnprovenPreviews++;
            }
            return JHostResult.Schedule(new JFrame(original,receiver,args));
        });
    }

    bool PaidNoCastCost(JValue ability)
    {
        var cost=C(ability,"getPayCosts","()"+ManaCostObject);
        if(cost.Reference==null)return false;
        return Items(C(cost,"getCostParts","()Ljava/util/List;")).All(part=>
            part.Reference?.ClassName=="forge/game/cost/CostPartMana"&&
            B(C(part,"getManaCostFor","("+SpellObject+")Lforge/card/mana/ManaCost;",ability),"isZero"));
    }

    bool CanReuseAlternateFacePreview(JValue[] args)
    {
        if(args[0].Int!=0||raidAlternativeCosts is not { } method)return false;
        var rt=g.Rt;
        if(rt.TryGetCallerLocal(method,1206,4,out var actual)){
            if(actual.Reference is {} source)neutralAlternateFaces.Remove(source);
            return false;
        }
        JValue alternate,casting;
        if(checkingActions&&rt.TryGetCallerLocal(method,125,4,out alternate)){
            if(!rt.TryGetCallerLocal(method,125,0,out casting))return false;
        }else if(raidOptionalCosts is not {} optional||!rt.TryGetCallerLocal(optional,110,2,out alternate)||
                 !rt.TryGetCallerLocal(optional,110,0,out casting))return false;
        if(alternate.Reference is not { ClassName:"forge/game/card/Card" } copy)return false;
        neutralAlternateFaces.Remove(copy);
        var printed=C(casting,"getHostCard","()"+BotCard);
        var hand=g.Enum(RaidPreviewZone,"Hand");
        if(!B(alternate,"isLKI")||B(alternate,"isFaceDown")||B(g.Stack,"isFrozen")||
           !InHandWithoutContinuous(printed)||!InHandWithoutContinuous(alternate))return false;
        var previous=raidCascadeProofFailure;
        bool safe=ProveCascadeOnlyStack(entryPreview:true,stableStateTail:true,neutralHandFace:true);
        raidCascadeProofFailure=previous;
        if(!safe)return false;
        neutralAlternateFaces.Add(copy,NeutralAlternateFace);
        neutralFacePreviews++;
        return true;

        bool InHandWithoutContinuous(JValue candidate){
            if(candidate.Reference?.ClassName!="forge/game/card/Card"||
               C(candidate,"isInZone","(L"+RaidPreviewZone+";)Z",hand).Int==0||
               Items(C(candidate,"getStaticCommandList","()Ljava/util/List;")).Length!=0)return false;
            if(rt.IsPlainCardWithoutContinuousEffects(candidate))return true;
            var continuous=g.Enum("forge/game/staticability/StaticAbilityMode","Continuous");
            return Items(C(candidate,"getStaticAbilities",RaidPreviewCollection))
                .Concat(Items(C(candidate,"getHiddenStaticAbilities",RaidPreviewCollection)))
                .All(trait=>C(trait,"checkMode","(Lforge/game/staticability/StaticAbilityMode;)Z",continuous).Int==0);
        }
    }

    bool HasNoExtrinsicKeywordSpell(JValue card)
    {
        var keywords = C(card,"getUnhiddenKeywords","()Lforge/game/keyword/KeywordCollection;");
        return Items(C(keywords,"getValues","()Ljava/util/Collection;"))
            .All(keyword => Items(C(keyword,"getAbilities","()Ljava/util/Collection;")).All(a => !B(a,"isSpell") || B(a,"isIntrinsic")));
    }

    bool ProveCascadeOnlyStack(bool entryPreview=false,JValue incoming=default,bool stableStateTail=false,bool neutralHandFace=false)
    {
        raidCascadeWorld.Clear();
        bool stable = true;
        var stack = g.Enum(RaidPreviewZone,"Stack");
        var battlefield = g.Enum(RaidPreviewZone,"Battlefield");
        var sideboard = g.Enum(RaidPreviewZone,"Sideboard");
        var continuous = g.Enum("forge/game/staticability/StaticAbilityMode","Continuous");
        const string cards = "Lforge/game/card/CardCollectionView;";
        var field = Items(C(g.Game,"getCardsIncludePhasingIn","(L" + RaidPreviewZone + ";)" + cards,battlefield));
        if ((!entryPreview&&B(g.Stack,"isFrozen")) || field.Any(card => B(card,"isPaired"))) return RejectCascadeProof("frozen or paired");
        const string handlerType = "forge/game/trigger/TriggerHandler";
        var handler = C(g.Game,"getTriggerHandler","()L" + handlerType + ";");
        foreach (string list in new[] { "activeTriggers", "delayedTriggers" })
            foreach (var trigger in Items(g.Rt.GetField(handler,handlerType,list,"Ljava/util/List;")))
                if (g.Rt.InspectEnumName(C(trigger,"getMode","()Lforge/game/trigger/TriggerType;")) is "Always" or "Immediate")
                    return RejectCascadeProof("state trigger");
        var world = Items(C(g.Game,"getCardsInGame","()" + cards)).Concat(g.Players.SelectMany(player =>
            Items(C(player,"getCardsIn","(L" + RaidPreviewZone + ";)" + cards,sideboard))));
        if(incoming.Reference!=null)world=world.Append(incoming);
        int incomingId=incoming.Reference==null?-1:C(incoming,"getId","()I").Int;
        var seen = new HashSet<JObject>();
        foreach (var card in world) {
            if (card.Reference != null) raidCascadeWorld.Add(card.Reference);
            if (g.Rt.IsPlainCardWithoutContinuousEffects(card)) continue;
            if (Items(C(card,"getStaticCommandList","()Ljava/util/List;")).Length != 0)
                return RejectCascadeProof("static command");

            var state = C(card,"getCurrentState","()" + RaidPreviewCardState);
            var relevant = PrintedStatics(state).Concat(Items(C(card,"getStaticAbilities",RaidPreviewCollection)))
                .Concat(Items(C(card,"getHiddenStaticAbilities",RaidPreviewCollection)));
            if (B(card,"hasSplitStates"))
                foreach (string face in new[] { "LeftSplit", "RightSplit" }) {
                    var half = C(card,"getState","(" + RaidPreviewCardFace + ")" + RaidPreviewCardState,g.Enum("forge/card/CardStateName",face));
                    if (half.Reference != null) relevant = relevant.Concat(PrintedStatics(half));
                }
            foreach (var trait in relevant) {
                if (trait.Reference == null || !seen.Add(trait.Reference) ||
                    C(trait,"checkMode","(Lforge/game/staticability/StaticAbilityMode;)Z",continuous).Int == 0) continue;
                var zones = g.Rt.GetField(trait,RaidPreviewStatic,"validHostZones","Ljava/util/EnumSet;");
                var host = C(trait,"getHostCard","()" + BotCard);
                var zone = C(host,"getLastKnownZone","()Lforge/game/zone/Zone;");
                var zoneType = zone.Reference == null ? default : C(zone,"getZoneType","()L" + RaidPreviewZone + ";");
                bool entering=incoming.Reference!=null&&C(host,"getId","()I").Int==incomingId;
                if (!B(trait,"isCharacteristicDefining")) {
                    if (zones.Reference == null) {
                        if (!entering&&!ReferenceEquals(zoneType.Reference,battlefield.Reference)) continue;
                    } else if (!Items(zones).Any(z => ReferenceEquals(z.Reference,stack.Reference) ||
                        ReferenceEquals(z.Reference,zoneType.Reference)||entering&&ReferenceEquals(z.Reference,battlefield.Reference))) continue;
                }

                var parameters = C(trait,"getMapParams","()Ljava/util/Map;");
                var signature = g.Rt.MapItems(parameters).ToDictionary(
                    entry => g.Rt.StringValue(entry.Key),entry => g.Rt.StringValue(entry.Value),StringComparer.Ordinal);
                string? Get(string key) => signature.TryGetValue(key,out string value) ? value : null;
                var layers = Items(C(trait,"getLayers","()Ljava/util/Set;")).Select(g.Rt.InspectEnumName).ToArray();
                if(stableStateTail&&(!IsStableStateStatic(trait,signature)||neutralHandFace&&
                   Get("AddKeyword")!=null&&Get("AffectedZone") is not (null or "Battlefield" or "Stack"))){
                    if(!neutralHandFace)stableStateTailBlockers.Add("SBA static "+Name(host));
                    stable=false;
                    continue;
                }
                if(entryPreview&&signature.ContainsKey("IgnoreEffectCost"))return RejectCascadeProof("ignore effect cost "+Name(host));
                if (layers.Any(layer => layer is "CONTROL" or "TEXT")) return RejectCascadeProof("control/text " + Name(host));
                if (layers.Contains("TYPE") && !(Name(host) == "Phenax, God of Deception" && Get("AffectedDefined") == "Self" &&
                    Get("RemoveType") == "Creature" && signature.Keys.All(key => key is "Mode" or "AffectedDefined" or "RemoveType" or
                        "CheckSVar" or "SVarCompare" or "Description"))) return RejectCascadeProof("type " + Name(host));
                if (!layers.Contains("ABILITIES")) continue;
                if (Name(host) == "Phenax, God of Deception" && Get("Affected") == "Creature.YouCtrl" && Get("AddAbility") == "PhenaxMill" &&
                    Get("AddSVar") == "PhenaxToughness" && signature.Keys.All(key => key is "Mode" or "Affected" or "AddAbility" or "AddSVar" or "Description"))
                    continue;
                if (signature.Keys.Any(key => key is not ("Mode" or "Affected" or "AffectedZone" or "AddKeyword" or "Description" or "EffectZone")))
                    return RejectCascadeProof("complex grants " + Name(host) + ": " + string.Join(",",signature.Keys));
                if (Get("AddKeyword") is "Menace" or "Trample" or "Menace & Lifelink") continue;
                if (Name(host) == "Imoti, Celebrant of Bounty" && Get("AddKeyword") == "Cascade" && Get("AffectedZone") == "Stack" &&
                    Get("Affected") == "Card.YouCtrl+cmcGE6+wasCast" && g.Rt.InspectEnumName(zoneType) == "Battlefield") {
                    continue;
                }
                return RejectCascadeProof("unknown grant " + Name(host) + ": " + Get("AddKeyword"));
            }
        }
        return stable;
    }

    IEnumerable<JValue> PrintedStatics(JValue state)
    {
        var printed = g.Rt.GetField(state,"forge/game/card/CardState","staticAbilities","Lforge/util/collect/FCollection;");
        return Items(printed).Concat(Items(C(state,"getIntrinsicKeywords","()Ljava/util/Collection;"))
            .SelectMany(keyword => Items(C(keyword,"getStaticAbilities","()Ljava/util/Collection;"))));
    }

    bool RejectCascadeProof(string detail)
    {
        raidCascadeProofFailure ??= detail;
        return false;
    }
}
