using Planeswalker.Core;
using Planeswalker.ForgeAot;

public sealed partial class HeadlessMatch
{
    int MinimumBlockers(JValue attacker,JValue defender)=>
        Math.Max(1,S(CombatUtil,"getMinNumBlockersForAttacker","("+BotCard+BotPlayer+")I",attacker,defender).Int);

    JHostResult CombatChoice(int seat,JValue combat,bool attacking)
    {
        if(phaseLesson!=null&&lessonStep==6)return PhaseLessonCombat(seat,combat,attacking);
        if(!HumanSeat(seat)){
            if(UsesTacticalBot(seat)&&(attacking?BotAttack(combat,seat):BotBlock(combat,seat)))return JHostResult.Complete();
            if(attacking)Attack(seat,combat,1);else Block(seat,combat);
            return JHostResult.Complete();
        }
        bool yielding=skippingTurn>=0&&(archenemyRoster!=null||skippingTurn==C(g.Phase,"getTurn","()I").Int);
        if(attacking&&yielding&&AttackDeclarationFits(seat,combat))
            return JHostResult.Complete();
        var candidates=Zone(0,"Battlefield").Where(card=>B(card,"isCreature")).ToArray();
        if(!attacking)return ChooseBlockers(combat,candidates,yielding);
        var pairs=new List<(JValue Card,JValue Target)>();
        var defenders=Items(C(combat,"getDefenders","()Lforge/util/collect/FCollectionView;"));
        foreach(var card in candidates)
            foreach(var target in defenders)
                if(S("forge/game/combat/CombatUtil","canAttack","(Lforge/game/card/Card;Lforge/game/GameEntity;)Z",card,target).Int!=0)
                    pairs.Add((card,target));
        return pairs.Count==0?JHostResult.Complete():ChooseAttackers(combat,pairs);
    }
    void ProjectCombat(MatchView view,JValue combat)
    {
        var board=view.players.SelectMany(p=>p.cards).Where(c=>c.zone=="Battlefield").ToDictionary(c=>c.id);
        var blocking=new Dictionary<int,List<int>>();
        foreach(var attacker in Items(C(combat,"getAttackers","()Lforge/game/card/CardCollection;"))){
            int id=C(attacker,"getId","()I").Int;
            if(!board.TryGetValue(id,out var row))continue;
            row.attacking=true;
            row.attackTarget=Target(C(combat,"getDefenderByAttacker","(Lforge/game/card/Card;)Lforge/game/GameEntity;",attacker));
            foreach(var blocker in Items(C(combat,"getBlockers","(Lforge/game/card/Card;)Lforge/game/card/CardCollection;",attacker))){
                int blockerId=C(blocker,"getId","()I").Int;
                if(!blocking.TryGetValue(blockerId,out var defended))blocking.Add(blockerId,defended=new List<int>());
                defended.Add(id);
            }
        }
        foreach(var row in board.Values){
            row.blockingAttackerIds=blocking.TryGetValue(row.id,out var defended)?defended.ToArray():Array.Empty<int>();
            row.blockingAttackerId=row.blockingAttackerIds.FirstOrDefault();
        }
    }
    sealed class BotDecisions(long seed)
    {
        readonly Random random=new(unchecked((int)(seed^(seed>>32))));
        // Hypothetical choices made while quoting a player's actions must not
        // consume the random stream for decisions that are actually played.
        internal Random? PreviewRandom {get;set;}
        Random CurrentRandom=>PreviewRandom??random;
        public int ChooseInteger(string kind,int minimum,int maximum)=>(int)(minimum+Math.Floor(CurrentRandom.NextDouble()*((long)maximum-minimum+1)));
        public int Choose(string kind,IEnumerable<string> offered,int? preferred=null){
            int count=offered.Count();
            if(count==0)throw new HostDecisionGap(kind+": no legal options");
            return preferred??CurrentRandom.Next(count);
        }
        public T Pick<T>(string kind,T[] values,Func<T,string> label)=>values[Choose(kind,values.Select(label))];
        public T[] Shuffle<T>(string kind,IEnumerable<T> values,Func<T,string> label){
            var list=values.ToArray();
            for(int i=list.Length-1;i>0;i--){int j=CurrentRandom.Next(i+1);(list[i],list[j])=(list[j],list[i]);}
            return list;
        }
    }
}
