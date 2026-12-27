// Experimental training host only. No assertions on card names or real player behavior.
using System.Collections;
using System.Reflection;
using Planeswalker.ForgeAot;

public sealed partial class HeadlessMatch
{
    // Pinned JRuntime audit guard. Never log VM random data or expose to actors.
    // Counterfactual choices use a private preview RNG. Abort the whole probe if
    // a VM randomness source, policy cursor or committed callback advances.
    static object? RandomField(object o,string name) =>
        (o.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic)
         ??throw new HostDecisionGap("unknown VM random-state layout")).GetValue(o);
    (object? ambient,Dictionary<int,long> states) ProbeRng() {
        var state=(IDictionary)RandomField(g.Rt,"randomStates")!;
        var copy=new Dictionary<int,long>();
        foreach(DictionaryEntry e in state)
            copy.Add((int)e.Key,(long)RandomField(e.Value!,"Seed")!);
        return (RandomField(g.Rt,"ambientSeed"),copy);
    }
    T CastingProbe<T>(Func<T> quote){
        if(checkingActions||training==null)throw new HostDecisionGap("recursive casting probe");
        var before=ProbeRng();
        var revision=training.Revision;
        var saved=tape.PreviewRandom;
        var recording=recordingCast;
        var oldMana=priorityManaSources.ToArray();
        var cache=(priorityHasManaModifiers,priorityManaReplacements,priorityQuoteRevision,raiseQuoteRevision);
        var delve=delvePlans.ToArray();
        Array.Clear(priorityManaSources,0,priorityManaSources.Length);
        priorityHasManaModifiers=null;priorityManaReplacements=null;
        priorityQuoteRevision=g.Rt.StaticSourceRevision;raiseQuoteRevision=-2;
        recordingCast=false;
        checkingActions=true;
        tape.PreviewRandom=new Random(0);
        try{return quote();}
        finally{
            tape.PreviewRandom=saved;
            checkingActions=false;
            recordingCast=recording;
            delvePlans.Clear();
            foreach(var p in delve)delvePlans.Add(p.Key,p.Value);
            oldMana.CopyTo(priorityManaSources,0);
            (priorityHasManaModifiers,priorityManaReplacements,priorityQuoteRevision,raiseQuoteRevision)=cache;
            var after=ProbeRng();
            if(revision!=training.Revision||!Equals(before.ambient,after.ambient)||
               before.states.Count!=after.states.Count||
               before.states.Any(p=>!after.states.TryGetValue(p.Key,out var s)||s!=p.Value))
                throw new HostDecisionGap("RNG or decision revision changed during quote");
        }
    }

    bool IsOffspring(JValue[] args)=>args[4].Int==1 && args[2].Reference!=null &&
        g.Rt.StringValue(C(args[2],"getOriginal","()Ljava/lang/String;")).StartsWith("Offspring:",StringComparison.Ordinal);

    // GameActionUtil.addExtraKeywordCost M2152 uses the combined spell cost,
    // not just the additional amount handed to PlayerController.addKeywordCost.
    bool OffspringPayable(JValue[] args,int seat){
        // Keep the original ability ID for previews (SpellAbility M9362).
        var host=C(args[0],"getHostCard","()Lforge/game/card/Card;");
        var clone=C(args[0],"copy","(Lforge/game/card/Card;Z)Lforge/game/spellability/SpellAbility;",host,JValue.I(1));
        var cost=C(clone,"getPayCosts","()Lforge/game/cost/Cost;");
        if(cost.Reference==null || ReferenceEquals(cost.Reference,C(args[0],"getPayCosts","()Lforge/game/cost/Cost;").Reference))
            throw new HostDecisionGap("missing detached keyword cost");
        var extra=C(args[1],"copy","()Lforge/game/cost/Cost;");
        C(cost,"add","(Lforge/game/cost/Cost;)Lforge/game/cost/Cost;",extra);
        C(clone,"setOptionalKeywordAmount","(Lforge/game/keyword/KeywordInterface;I)V",args[2],JValue.I(1));
        var adjusted=S("forge/game/cost/CostAdjustment","adjust",
            "(Lforge/game/cost/Cost;Lforge/game/spellability/SpellAbility;Z)Lforge/game/cost/Cost;",
            cost,clone,JValue.I(0));
        return CanPayPart(adjusted,clone,g.Players[seat],false)
          && CanFundMana(C(adjusted,"getCostMana","()Lforge/game/cost/CostPartMana;"),clone,seat);
    }

    JValue[][] SupportedOptions(JValue sa,JValue[] offered,int seat){
        bool Gift(JValue option)=>g.Rt.InspectEnumName(C(option,"getType",
            "()Lforge/game/spellability/OptionalCost;"))=="PromiseGift";
        if(!offered.Any(Gift))return OptionalCostOptions(sa,offered,seat);
        // Preserve the existing optional powerset order and cost checks, and
        // test targets on exactly that variant without allocating another SA.
        if(offered.Length>16)throw new HostDecisionGap("oversized optional cost set");
        return CastingProbe(()=>{
            var valid=new List<JValue[]>();
            for(int mask=0;mask<(1<<offered.Length);mask++){
                var chosen=offered.Where((_,i)=>(mask&(1<<i))!=0).ToArray();
                var spell=S("forge/game/GameActionUtil","addOptionalCosts",
                    "(Lforge/game/spellability/SpellAbility;Ljava/util/List;)Lforge/game/spellability/SpellAbility;",
                    sa,g.Rt.ListOf(chosen));
                var cost=C(spell,"getPayCosts","()Lforge/game/cost/Cost;");
                var adjusted=S("forge/game/cost/CostAdjustment","adjust",
                    "(Lforge/game/cost/Cost;Lforge/game/spellability/SpellAbility;Z)Lforge/game/cost/Cost;",
                    cost,spell,JValue.I(0));
                if(!CanPayPart(adjusted,spell,g.Players[seat],false)||
                   !CanFundMana(C(adjusted,"getCostMana","()Lforge/game/cost/CostPartMana;"),spell,seat))continue;
                if(!chosen.Any(Gift)||GiftTargets(sa,spell))valid.Add(chosen);
            }
            if(valid.Count==0)throw new HostDecisionGap("no complete casting option");
            return valid.ToArray();
        });
    }

    bool GiftTargets(JValue ability,JValue spell){
        if(ReferenceEquals(spell.Reference,ability.Reference)||!B(spell,"isGiftPromised"))
            throw new HostDecisionGap("expected detached gift spell");
        var source=C(spell,"getHostCard","()Lforge/game/card/Card;");
        var old=C(source,"getCastSA","()Lforge/game/spellability/SpellAbility;");
        var chain=new List<JValue>();
        var original=ability;
        var seen=new HashSet<JObject>();
        for(var sa=spell;sa.Reference!=null;sa=C(sa,"getSubAbility","()Lforge/game/spellability/AbilitySub;")){
            if(!seen.Add(sa.Reference)||seen.Count>32||original.Reference==null||ReferenceEquals(sa.Reference,original.Reference))
                throw new HostDecisionGap("unsafe gift target preview");
            original=C(original,"getSubAbility","()Lforge/game/spellability/AbilitySub;");
            if(!B(sa,"usesTargeting"))continue;
            if(B(sa,"isDividedAsYouChoose")||C(sa,"hasParam","(Ljava/lang/String;)Z",g.S("TargetingPlayer")).Int!=0)
                throw new HostDecisionGap("unsupported gift target topology");
            // CardFactory.copySpellAbility shares TargetRestrictions. Its
            // applyTargetTextChanges mutates validTgts, so detach both layers.
            // TargetRestrictions is not Cloneable in the pinned runtime.
            // Mirror a *field snapshot* for this exact Java data object only.
            const string cls="forge/game/spellability/TargetRestrictions",desc="[Ljava/lang/String;";
            var live=C(sa,"getTargetRestrictions","()Lforge/game/spellability/TargetRestrictions;").Reference;
            if(live==null||live.ClassName!=cls)throw new HostDecisionGap("unsupported gift restriction class");
            var tr=JValue.R(g.Rt.Allocate(cls));
            var snapshot=typeof(JRuntime).GetMethod("CopyInstanceFields",BindingFlags.Instance|BindingFlags.NonPublic)
                ??throw new HostDecisionGap("missing VM field copier");
            snapshot.Invoke(g.Rt,new object[]{live,tr.Reference!});
            var labels=g.Rt.GetField(tr,cls,"validTgts",desc);
            var copy=JValue.R(g.Rt.NewArray("Ljava/lang/String;",g.Rt.ArrayLength(labels)));
            for(int i=0;i<g.Rt.ArrayLength(copy);i++)g.Rt.ArrayStore(copy,i,g.Rt.ArrayLoad(labels,i));
            g.Rt.PutField(tr,cls,"validTgts",desc,copy);
            C(sa,"setTargetRestrictions","(Lforge/game/spellability/TargetRestrictions;)V",tr);
            C(sa,"resetTargets","()V");
            chain.Add(sa);
        }
        // AbilityUtils Count$PromisedGift reads Card.castSA. The direct
        // getter/setter are M4721/4722. Never substitute the real card zone.
        try{
            C(source,"setCastSA","(Lforge/game/spellability/SpellAbility;)V",spell);
            return Search(0);
        }finally{
            C(source,"setCastSA","(Lforge/game/spellability/SpellAbility;)V",old);
        }

        bool Search(int index){
            if(index==chain.Count)
                return C(g.Stack,"hasLegalTargeting","(Lforge/game/spellability/SpellAbility;)Z",spell).Int!=0 &&
                    S("forge/game/staticability/StaticAbilityMustTarget","meetsMustTargetRestriction",
                        "(Lforge/game/spellability/SpellAbility;)Z",spell).Int!=0;
            var sa=chain[index];
            var tr=C(sa,"getTargetRestrictions","()Lforge/game/spellability/TargetRestrictions;");
            var min=C(sa,"getMinTargets","()I").Int;
            var max=C(sa,"getMaxTargets","()I").Int;
            if(min<0||min>max)throw new HostDecisionGap("bad gift target bounds");
            var targets=C(sa,"getTargets","()Lforge/game/spellability/TargetChoices;");
            var all=Items(C(tr,"getAllCandidates","(Lforge/game/spellability/SpellAbility;)Ljava/util/List;",sa)).ToList();
            var stack=g.Enum("forge/game/zone/ZoneType","Stack");
            all.RemoveAll(c=>g.Rt.IsInstance(c.Reference!,"forge/game/card/Card")&&
                C(c,"isInZone","(Lforge/game/zone/ZoneType;)Z",stack).Int!=0);
            bool allowStack=Items(C(tr,"getZone","()Ljava/util/List;")).Any(z=>g.Rt.InspectEnumName(z)=="Stack");
            if(allowStack)foreach(var item in Items(g.Stack))
                all.Add(C(item,"getSpellAbility","()Lforge/game/spellability/SpellAbility;"));
            var used=new HashSet<JObject>();
            return min<=all.Count && TryTargets(0);
            bool TryTargets(int n){
                if(n>=min && B(sa,"isTargetNumberValid") && Search(index+1))return true;
                if(n>=max)return false;
                foreach(var c in all){
                    if(used.Contains(c.Reference!))continue;
                    if(g.Rt.IsInstance(c.Reference!,"forge/game/spellability/SpellAbility")
                        ? !allowStack||C(sa,"canTargetSpellAbility","(Lforge/game/spellability/SpellAbility;)Z",c).Int==0
                        : C(sa,"canTarget","(Lforge/game/GameObject;)Z",c).Int==0)continue;
                    if(C(targets,"add","(Lforge/game/GameObject;)Z",c).Int==0)continue;
                    used.Add(c.Reference!);
                    try{if(TryTargets(n+1))return true;}
                    finally{
                        if(C(targets,"remove","(Ljava/lang/Object;)Z",c).Int==0)
                            throw new HostDecisionGap("gift target rollback");
                        used.Remove(c.Reference!);
                    }
                }
                return false;
            }
        }
    }
}
