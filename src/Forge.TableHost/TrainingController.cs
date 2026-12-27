using Planeswalker.ForgeAot;
using Planeswalker.ForgeConsole;
using Planeswalker.TableHost;

public sealed record TrainingDecision(int Seat,int Revision,int Turn,string Kind,string Method,
    object Visible,string[] Candidates,int Min,int Max,int[] Suggested);
public sealed record TrainingResult(int Winner,int Turn,int First,int Decisions,int DifferentialChecks,
    Dictionary<string,int[]> Hits,bool IsGameOver,bool HasOutcome,bool[] Won,bool[] Lost);

public interface ISeatPolicy
{
    int[] Respond(TrainingDecision frame);
}

sealed class TrainingController
{
    sealed class Rule : ISeatPolicy
    {
        public int[] Respond(TrainingDecision d)=>d.Suggested;
    }
    sealed class Remote(Func<TrainingDecision,int[]> exchange,string mode) : ISeatPolicy
    {
        public int[] Respond(TrainingDecision d)
        {
            var reply=exchange(d);
            if(mode=="record"&&!d.Suggested.SequenceEqual(reply))
                throw new HostDecisionGap("record policy attempted to alter rule answer");
            return reply; // replay also compares the complete observation on the IPC side.
        }
    }
    internal readonly ISeatPolicy[] Policies;
    internal readonly Dictionary<string,int[]> Hits = new();
    internal int First, Revision;
    internal readonly bool Differential;
    internal TrainingController(string[] modes,Func<TrainingDecision,int[]> exchange,int first,bool differential)
    {
        if(modes.Length!=2||first is <0 or >1)throw new ArgumentException("need two seats and a starting seat");
        Policies=modes.Select<string,ISeatPolicy>(m=>m switch{
            "rule"=>new Rule(),
            "record" or "external" or "replay"=>new Remote(exchange,m),
            _=>throw new ArgumentException("unknown seat policy")
        }).ToArray();
        First=first;
        Differential=differential;
    }
}

public sealed partial class HeadlessMatch
{
    readonly TrainingController? training;
    public static TrainingResult Train(CardDatabase db,byte[] types,byte[] messages,string[][] decks,
        long seed,int first,string[] modes,Func<TrainingDecision,int[]> exchange,int maxTurns=80,bool differential=false)
    {
        if(decks.Length!=2||decks.Any(d=>d.Length!=40)||maxTurns<1)
            throw new ArgumentException("M2 needs exactly two 40-card decks and a positive turn budget");
        var controller=new TrainingController(modes,exchange,first,differential);
        var match=new HeadlessMatch(db,types,ReadDuelLocalization(messages),
            DuelDeck.FromDraft(decks[0],Array.Empty<string>()),DuelDeck.FromDraft(decks[1],Array.Empty<string>()),
            seed,null,TableBotStyle.Replay,false,training:controller);
        return match.TrainingLoop(maxTurns);
    }

    int TrainingTurn()=>C(g.Phase,"getTurn","()I").Int;

    TrainingResult TrainingLoop(int limit)
    {
        while(preparing!.MoveNext()){}
        preparing.Dispose(); preparing=null;
        StartOpeningHand();
        while(g.Rt.RunSlice(500000,50)!=JRunState.Completed)
            if(Waiting)throw new HostDecisionGap("Unexpected UI wait in training");
        running=false;
        FinishOpening();
        int steps=0;
        while(!B(g.Game,"isGameOver")){
            if(TrainingTurn()>limit)throw new HostDecisionGap("turn_limit");
            if(++steps>limit*1000L)throw new HostDecisionGap("state_loop");
            priorityDecisions=0;
            g.Rt.InvokeSynchronousWithBudget("forge/game/phase/PhaseHandler","mainLoopStep","()V",g.Phase,[],500000000);
        }
        var outcome=C(g.Game,"getOutcome","()Lforge/game/GameOutcome;");
        if(outcome.Reference==null)throw new HostDecisionGap("missing game outcome");
        var won=g.Players.Select(p=>B(p,"hasWon")).ToArray();
        var lost=g.Players.Select(p=>B(p,"hasLost")).ToArray();
        int winner=won[0]?0:won[1]?1:-1;
        if(winner>=0&&(won[1-winner]||lost[winner]||!lost[1-winner])||winner<0&&lost[0]!=lost[1])
            throw new HostDecisionGap("contradictory game outcome");
        return new TrainingResult(winner,TrainingTurn(),training!.First,training.Revision,TrainingDifferentials,training.Hits,
            B(g.Game,"isGameOver"),outcome.Reference!=null,won,lost);
    }

    int[] TrainingAsk(int seat,string method,string kind,string[] candidates,int min,int max,int[] suggested)
    {
        if(checkingActions)throw new HostDecisionGap("speculative decision escaped");
        var t=training!;
        if(++t.Revision>10000)throw new HostDecisionGap("state_loop");
        var d=new TrainingDecision(seat,t.Revision,TrainingTurn(),kind,method,
            ProjectFor(seat,trainingKnowledge),candidates,min,max,suggested);
        var result=t.Policies[seat].Respond(d);
        TrainingCodec.Validate(kind,candidates,min,max,result);
        return result;
    }

    List<JValue> TrainingActions(int seat)
    {
        var previous=tape.PreviewRandom;
        Array.Clear(priorityManaSources,0,priorityManaSources.Length);
        priorityHasManaModifiers=null; priorityManaReplacements=null;
        raiseQuoteRevision=-2; priorityQuoteRevision=g.Rt.StaticSourceRevision;
        delvePlans.Clear();
        var legal=new List<JValue>();
        checkingActions=true;
        tape.PreviewRandom=new Random(0);
        try {
            foreach(var _ in CollectActions(seat,botPolicy:false,legal)){}
            return legal;
        } finally {tape.PreviewRandom=previous;checkingActions=false;}
    }

    JValue TrainingPriority(int seat)
    {
        if(++priorityDecisions>256)throw new HostDecisionGap("state_loop priority");
        string[] Labels(List<JValue> offered)=>new[]{"pass"}.Concat(offered.Select(a=>
            (B(a,"isLandAbility")?"land:":B(a,"isSpell")?"cast:":B(a,"isManaAbility")?"mana:":"activate:")
            +TrainingLabel(seat,a))).ToArray();
        if(training!.Differential)TrainingDifferential(seat,()=>Labels(TrainingActions(seat)));
        var legal=TrainingActions(seat);
        var labels=Labels(legal);
        int prefer=Array.FindIndex(labels,x=>x.StartsWith("land:",StringComparison.Ordinal));
        if(prefer<0)prefer=Array.FindIndex(labels,x=>x.StartsWith("cast:",StringComparison.Ordinal));
        int action=TrainingAsk(seat,"chooseSpellAbilityToPlay","Priority",labels,1,1,[Math.Max(0,prefer)])[0];
        return action==0?default:g.Rt.ListOf([legal[action-1]]);
    }

    void TrainingCombat(int seat,JValue combat,bool attack)
    {
        var bodies=Zone(seat,"Battlefield").Where(card=>B(card,"isCreature")).ToArray();
        if(!attack){
            TrainingBlocks(seat,combat,bodies);
            return;
        }
        TrainingAttack(seat,combat,bodies);
    }
}
