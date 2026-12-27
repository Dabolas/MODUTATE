using Planeswalker.ForgeAot;

public sealed partial class HeadlessMatch
{
    // One fixed-cardinality, non-divided target clause of a copy. The old
    // TargetChoices remains untouched, even when the copy aliases the original.
    JValue ReselectCopiedTargets(int seat,JValue sa,JValue old,JValue predicate)
    {
        var slots=Items(old).ToArray();
        if(slots.Length!=C(old,"size","()I").Int || slots.Length<2 ||
                slots.Any(v=>v.Reference==null) ||
                slots.Select(v=>v.Reference).Distinct().Count()!=slots.Length)
            throw new HostDecisionGap("invalid copy target slots");
        var restriction=C(sa,"getTargetRestrictions","()Lforge/game/spellability/TargetRestrictions;");
        bool stackAllowed=Items(C(restriction,"getZone","()Ljava/util/List;"))
            .Any(z=>g.Rt.InspectEnumName(z)=="Stack");
        var stack=g.Enum("forge/game/zone/ZoneType","Stack");
        string Visible(JValue v){
            string label=TrainingLabel(seat,v);
            if(label is "hidden" or "option" or "none")
                throw new HostDecisionGap("unverified copy target visibility");
            return label;
        }
        JValue Rebuild(int omit){
            C(sa,"clearTargets","()V");
            var current=C(sa,"getTargets","()Lforge/game/spellability/TargetChoices;");
            if(ReferenceEquals(current.Reference,old.Reference))throw new HostDecisionGap("copy alias");
            for(int j=0;j<slots.Length;j++)
                if(j!=omit && C(current,"add","(Lforge/game/GameObject;)Z",slots[j]).Int==0)
                    throw new HostDecisionGap("could not reserve other copy targets");
            return current;
        }
        bool commit=false;
        try{
            bool changed=false;
            for(int i=0;i<slots.Length;i++){
                // Recheck each new target in the presence of every other slot.
                // Keeping the old choice needs no fresh target-legality check.
                Rebuild(i);
                var legal=new List<JValue>();
                void Offer(JValue v){
                    if(v.Reference==null || slots.Any(t=>ReferenceEquals(t.Reference,v.Reference)) ||
                            legal.Any(t=>ReferenceEquals(t.Reference,v.Reference)))return;
                    if(g.Rt.IsInstance(v.Reference,"forge/game/card/Card") &&
                            C(v,"isInZone","(Lforge/game/zone/ZoneType;)Z",stack).Int!=0)return;
                    bool spell=g.Rt.IsInstance(v.Reference,"forge/game/spellability/SpellAbility");
                    if(spell && !stackAllowed)return;
                    if((spell?C(sa,"canTargetSpellAbility","(Lforge/game/spellability/SpellAbility;)Z",v):
                            C(sa,"canTarget","(Lforge/game/GameObject;)Z",v)).Int==0)return;
                    if(predicate.Reference!=null && C(predicate,"test","(Ljava/lang/Object;)Z",v).Int==0)return;
                    legal.Add(v);
                }
                foreach(var v in Items(C(restriction,"getAllCandidates",
                        "(Lforge/game/spellability/SpellAbility;)Ljava/util/List;",sa)))Offer(v);
                if(stackAllowed)foreach(var entry in Items(g.Stack))
                    Offer(C(entry,"getSpellAbility","()Lforge/game/spellability/SpellAbility;"));
                string keep=$"keep:{i+1}/{slots.Length}:"+Visible(slots[i]);
                string[] options=new[]{keep}.Concat(legal.Select(Visible)).ToArray();
                int index=TrainingAsk(seat,"chooseNewTargetsFor","ChooseTargets",options,1,1,[0])[0];
                if(index==0)continue;
                slots[i]=legal[index-1];
                changed=true;
            }
            if(!changed)return default; // caller restores original TargetChoices
            var result=Rebuild(-1);
            if(!B(sa,"isTargetNumberValid") || C(result,"size","()I").Int!=slots.Length)
                throw new HostDecisionGap("copy target cardinality");
            commit=true;
            return result;
        }finally{
            if(!commit)C(sa,"setTargets","(Lforge/game/spellability/TargetChoices;)V",old);
        }
    }
}
