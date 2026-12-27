// Policy wire formats are deliberately narrower than HostDecision. Values such
// as numbers and costs must be offered explicitly; no implicit free-text fallback.
public static class TrainingCodec
{
    static readonly string[] Kinds = {
        "ChooseTargets","Priority","PayCosts","ChooseMode","ChooseCards","ChoosePlayer",
        "ChooseNumber","ChooseName","ChooseType","ChooseColor","OrderCards","OrderTriggers",
        "ChooseReplacement","Mulligan","ChooseBottomCards","DeclareAttackers","DeclareBlockers",
        "AssignDamage","Discard","Sacrifice","Reveal","Acknowledge","Confirm","Vote",
        "DungeonRoom","Sideboard","Other"
    };

    static bool Registered(string kind) => kind is
        "Priority" or "Mulligan" or "ChooseBottomCards" or "DeclareAttackers" or
        "DeclareBlockers" or "Discard" or "ChooseCards" or "ChooseTargets" or
        "ChooseNumber" or "ChooseName" or "ChooseColor" or "ChooseType" or "AssignDamage" or "Confirm" or "ChooseReplacement" or
        "OrderCards" or "OrderTriggers" or "Sacrifice" or "PayCosts" or "ChooseMode";

    internal static (int,int) EffectBounds(int available,int min,int max)
    {
        if(available<0 || min<0 || min>max)throw new HostDecisionGap("invalid effect cardinality");
        return (Math.Min(min,available),Math.Min(max,available));
    }

    internal static int[][] RepeatingModes(int[] costs,int minimum,int maximum,int budget)
    {
        if(minimum<0||maximum<minimum||maximum>32||budget<0||costs.Any(x=>x<=0))
            throw new HostDecisionGap("invalid repeated mode parameters");
        var result=new List<int[]>();
        var stack=new int[maximum];
        int visited=0;
        void Visit(int start,int count,int left){
            if(++visited>16384)throw new HostDecisionGap("repeated mode search budget");
            if(count<maximum)
                for(int i=start;i<costs.Length;i++)if(costs[i]<=left){
                    stack[count]=i;
                    Visit(i,count+1,left-costs[i]);
                }
            if(count>=minimum)result.Add(stack.Take(count).ToArray());
        }
        Visit(0,0,budget);
        if(result.Count==0)throw new HostDecisionGap("no legal modal combination");
        return result.ToArray();
    }

    internal static int[] ColorSets(int[] masks,int min,int max)
    {
        if(masks.Length>0)ColorChoices(masks);
        (min,max)=EffectBounds(masks.Length,min,max);
        var valid=new List<int>();
        for(int subset=0;subset<(1<<masks.Length);subset++){
            int result=0,count=0;
            for(int i=0;i<masks.Length;i++)if((subset&(1<<i))!=0){count++;result|=masks[i];}
            if(count>=min&&count<=max)valid.Add(result);
        }
        return valid.ToArray();
    }

    internal static string[] ColorChoices(int[] masks)
    {
        if(masks.Length is <1 or >5 || masks.Distinct().Count()!=masks.Length)
            throw new HostDecisionGap("invalid chooseColor set");
        return masks.Select(m=>m switch{
            1=>"color:W",2=>"color:U",4=>"color:B",8=>"color:R",16=>"color:G",
            _=>throw new HostDecisionGap("invalid chooseColor mask")
        }).ToArray();
    }

    public static void Validate(string kind,string[] candidates,int min,int max,int[] selected)
    {
        // The VM adapter owns legality of the offered set and the final transaction.
        if (!Registered(kind))
            throw new HostDecisionGap("Unsupported training choice "+kind);
        if (candidates==null || selected==null || min<0 || max<min || max>candidates.Length ||
            selected.Length<min || selected.Length>max ||
            (kind=="AssignDamage" && (min!=1 || max!=1)) ||
            (kind is "Priority" or "Mulligan" or "Confirm" or "ChooseNumber" or "ChooseName" or "ChooseColor" && (min!=1 || max!=1)) ||
            (kind is "OrderCards" or "OrderTriggers" && (min!=candidates.Length || max!=min)))
            throw new HostDecisionGap("IllegalAnswer "+kind+" count or bounds");
        for (int i=0;i<selected.Length;i++) {
            if ((uint)selected[i]>=(uint)candidates.Length)
                throw new HostDecisionGap("IllegalAnswer "+kind+" out of range");
            for (int j=0;j<i;j++)
                if (selected[i]==selected[j]) throw new HostDecisionGap("IllegalAnswer duplicate "+kind);
        }
    }

    public static string[] SelfTest()
    {
        TrainingDamage.SelfTest();
        var combos=RepeatingModes([1,2,3],0,5,5);
        if(combos.Length!=16 || combos.Any(v=>v.Sum(i=>i+1)>5) ||
            !combos.Any(v=>v.SequenceEqual(new[]{1,2})) || !combos.Any(v=>v.Length==5))
            throw new InvalidOperationException("repeated modes");
        if(EffectBounds(0,1,1)!=(0,0) || EffectBounds(2,3,4)!=(2,2)
           || EffectBounds(4,1,3)!=(1,3) || !ColorSets([1,8,16],2,2).SequenceEqual(new[]{9,17,24}))
            throw new InvalidOperationException("M4 choice cardinality");
        try { EffectBounds(1,2,1); throw new InvalidOperationException("inverted effect bounds"); }
        catch(HostDecisionGap){}
        // Domain validation runs before transport, even for a forced singleton.
        var colors=ColorChoices([16,2,1,8,4]);
        if(!colors.SequenceEqual(new[]{"color:G","color:U","color:W","color:R","color:B"}))
            throw new InvalidOperationException("chooseColor order");
        for(int i=0;i<colors.Length;i++)Validate("ChooseColor",colors,1,1,[i]);
        foreach(var bad in new int[][]{[],[0],[1,1],[3],[32]}){
            try { ColorChoices(bad);throw new InvalidOperationException("chooseColor domain"); }
            catch(HostDecisionGap) { }
        }
        // A rejected notification means that no unsolicited policy reply is accepted.
        bool Reject(string kind,int min,int max,params int[] response) {
            try { Validate(kind,new[]{"a","b"},min,max,response);return false; }
            catch(HostDecisionGap) { return true; }
        }
        if(!Reject("ChooseColor",0,1,0)||!Reject("ChooseColor",1,2,1))
            throw new InvalidOperationException("chooseColor cardinality");
        return Kinds.Select(kind=>{
            if(!Registered(kind)) {
                if(!Reject(kind,1,1,0)) throw new InvalidOperationException(kind);
                return kind+":explicit-reject";
            }
            int count=kind is "OrderCards" or "OrderTriggers" ? 2 : 1;
            Validate(kind,new[]{"a","b"},count,count,count==1?new[]{1}:new[]{1,0});
            if(!Reject(kind,count,count) || !Reject(kind,count,count,count==1?new[]{2}:new[]{0,2})
                || !Reject(kind,2,2,0,0))
                throw new InvalidOperationException(kind);
            return kind+":accept+reject";
        }).ToArray();
    }
}
