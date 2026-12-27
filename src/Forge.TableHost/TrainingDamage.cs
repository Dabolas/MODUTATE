using Planeswalker.ForgeAot;

// Prefix domains avoid enumerating every weak composition of the total.
// The order and defender come from Forge's assignCombatDamage arguments.
internal static class TrainingDamage
{
    // C0513 skips non-positive attackers, but its blocker path forwards
    // getNetCombatDamage verbatim. CR 510.1a assigns no damage at power <= 0.
    // Never turn a mismatched signed amount into a valid allocation.
    internal static int Assignable(int offered,int net)
    {
        if(offered<0 && offered!=net)
            throw new HostDecisionGap("inconsistent negative combat damage offer");
        return Math.Max(0,offered);
    }

    internal static int Minimum(int left,int lethal,bool last,bool ordered,
        bool toDefender,bool freely,bool earlierLethal)
    {
        if(last && (!toDefender || (!freely && !earlierLethal)))return left;
        if(!freely && (ordered || last))return Math.Min(left,lethal);
        return 0;
    }

    // Independent terminal predicate. The final slot is the null-key spill
    // entry recognized by Forge, and must be zero without a legal defender.
    internal static bool Legal(int total,int[] lethal,int[] split,bool ordered,bool toDefender,bool freely)
    {
        if(total<0 || split.Length!=lethal.Length+1 || split.Any(n=>n<0) ||
            split.Sum(n=>(long)n)!=total || (split[^1]>0&&!toDefender))return false;
        if(freely)return true;
        bool earlierLethal=true;
        for(int i=0;i<lethal.Length;i++){
            if(ordered && !earlierLethal && split[i]>0)return false;
            earlierLethal&=split[i]>=lethal[i];
        }
        return earlierLethal || split[^1]==0;
    }

    internal static void SelfTest()
    {
        if(Assignable(-3,-3)!=0 || Assignable(-1,-1)!=0 || Assignable(0,0)!=0 ||
           Assignable(3,3)!=3 || !Legal(0,[3],[0,0],false,false,false))
            throw new InvalidOperationException("AssignDamage signed power");
        try {
            Assignable(-1,3);
            throw new InvalidOperationException("AssignDamage inconsistent power");
        } catch(HostDecisionGap) { }
        // Exhaustively compare emitted prefixes against the legal set for
        // two unequal blockers, including prior damage and deathtouch.
        foreach(var limits in new int[][]{[2,3],[0,2],[1,1]})
        foreach(bool ordered in new[]{false,true})
        foreach(bool spill in new[]{false,true})
        for(int d=0;d<=7;d++)
        for(int a=0;a<=d;a++)
        for(int b=0;b<=d-a;b++){
            bool allowed=a>=Minimum(d,limits[0],false,ordered,spill,false,true) &&
                b>=Minimum(d-a,limits[1],true,ordered,spill,false,a>=limits[0]);
            if(allowed!=Legal(d,limits,[a,b,d-a-b],ordered,spill,false))
                throw new InvalidOperationException("AssignDamage prefix mismatch");
        }
        if(!Legal(4,[2,3],[1,3,0],false,false,false) ||
            Legal(4,[2,3],[1,3,0],true,false,false) ||
            !Legal(6,[2,3],[2,3,1],false,true,false) ||
            Legal(6,[2,3],[1,4,1],false,true,false) ||
            Legal(6,[2,3],[2,3,1],false,false,false) ||
            Legal(6,[2,3],[2,3,0],false,true,false) ||
            Legal(3,[1,1],[-1,4,0],false,false,false) ||
            !Legal(3,[1,1],[1,1,1],true,true,false))
            throw new InvalidOperationException("AssignDamage conservation / lethal");
    }
}

public sealed partial class HeadlessMatch
{
    JValue TrainingCombatDamage(int seat,JValue[] args)
    {
        var source=args[0];
        var recipients=Items(args[1]);
        var defender=args[4];
        int offered=args[3].Int;
        int total=TrainingDamage.Assignable(offered,
            offered<0?C(source,"getNetCombatDamage","()I").Int:offered);
        bool ordered=args[5].Int==0;
        bool Keyword(string k)=>C(source,"hasKeyword","(Ljava/lang/String;)Z",g.S(k)).Int!=0;
        bool freely=!ordered && Keyword("You may assign CARDNAME's combat damage divided as you choose among defending player and/or any number of creatures they control.");
        bool toDefender=defender.Reference!=null && (recipients.Length==0 || freely ||
            Keyword("Trample") || (Keyword("Trample:Planeswalker") &&
            g.Rt.IsInstance(defender.Reference,"forge/game/card/Card")));
        if(recipients.Length==0 && !toDefender && total>0)
            throw new HostDecisionGap("invalid combat damage offer");
        var result=new List<KeyValuePair<JValue,JValue>>();
        if(total==0)return g.Rt.MapOf(result);
        string src=TrainingLabel(seat,source);
        int n=recipients.Length;
        var split=new int[n+1];
        var lethal=new int[n];
        bool earlierLethal=true;
        int left=total;
        bool deathtouch=Keyword("Deathtouch");
        for(int i=0;i<n;i++){
            var card=recipients[i];
            if(card.Reference==null || recipients.Take(i).Any(v=>ReferenceEquals(v.Reference,card.Reference)))
                throw new HostDecisionGap("invalid or duplicate combat damage recipient");
            // Match DuelDamageDecisions: the VM computes marked damage, lethal
            // modifiers, current toughness and the one-point deathtouch rule.
            lethal[i]=Math.Max(0,C(card,"getExcessDamageValue","(Z)I",JValue.I(deathtouch?1:0)).Int);
            int min=TrainingDamage.Minimum(left,lethal[i],i==n-1,ordered,toDefender,freely,earlierLethal);
            if(left-min>4095)throw new HostDecisionGap("combat damage integer domain exceeds 4096");
            int prefer=Math.Max(min,Math.Min(left,lethal[i]));
            int[] options=Enumerable.Range(min,left-min+1).ToArray();
            (options[0],options[prefer-min])=(options[prefer-min],options[0]);
            string dst=TrainingLabel(seat,card);
            string[] labels=n==1 && !toDefender ? [dst] : options.Select(amount=>
                $"damage:{amount}:{left}:{lethal[i]}:{i}:{n}:{src}->{dst}").ToArray();
            int choice=TrainingAsk(seat,"assignCombatDamage","AssignDamage",labels,1,1,[0])[0];
            split[i]=options[choice];
            earlierLethal&=split[i]>=lethal[i];
            left-=split[i];
        }
        split[n]=left;
        if(!TrainingDamage.Legal(total,lethal,split,ordered,toDefender,freely))
            throw new HostDecisionGap("illegal combat damage split");
        for(int i=0;i<n;i++)
            if(split[i]>0)result.Add(new(recipients[i],g.Rt.BoxInt(split[i])));
        // Both damage loops in C0513.Generated.cs expect null as defender.
        if(left>0)result.Add(new(default,g.Rt.BoxInt(left)));
        return g.Rt.MapOf(result);
    }
}
