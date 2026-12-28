using Planeswalker.ForgeAot;

public sealed partial class HeadlessMatch
{
    // These are restrictions on the whole declaration, not the number of edges
    // aimed at one target. Consult the live keywords (including granted effects).
    int TrainingCompany(JValue body,bool attacking)
    {
        var verb=attacking?"attack":"block";
        if(BotKeyword(body,"CARDNAME can't "+verb+" unless at least two other creatures "+verb+"."))return 3;
        return BotKeyword(body,"CARDNAME can't attack or block alone.") ||
               BotKeyword(body,"CARDNAME can't "+verb+" alone.") ? 2 : 1;
    }

    void TrainingAttack(int seat,JValue combat,JValue[] bodies)
    {
        var targets=Items(C(combat,"getDefenders","()Lforge/util/collect/FCollectionView;"));
        var pairs=new List<(JValue Body,JValue Target,int Minimum)>();
        foreach(var b in bodies){
            int minimum=TrainingCompany(b,true);
            foreach(var t in targets){
                if(S(CombatUtil,"canAttack","("+BotCard+"Lforge/game/GameEntity;)Z",b,t).Int==0)continue;
                pairs.Add((b,t,minimum));
            }
        }
        // Prune until stable: an impossible three-body cohort cannot support
        // a two-body cohort. Two defenders never turn one creature into two.
        int count;
        do {
            count=pairs.Select(p=>p.Body.Reference).Distinct().Count();
        } while(pairs.RemoveAll(p=>p.Minimum>count)>0);

        var attackers=new HashSet<JObject>();
        var declaration=new List<(JValue Body,JValue Target)>();
        int required=0;
        // An empty declaration may be illegal even if every individual edge
        // passes canAttack. Use the same optimum as CombatUtil.validateAttackers.
        // Quote hypothetical maps only: never declare an attack during a probe.
        if(pairs.Count>0){
            var constraints=C(combat,"getAttackConstraints","()Lforge/game/combat/AttackConstraints;");
            var empty=g.New("java/util/HashMap","()V");
            int Violations(JValue assignment)=>C(constraints,"countViolations","(Ljava/util/Map;)I",assignment).Int;
            int none=Violations(empty);
            if(none!=0){
                var best=ForgeAttackPlan(combat);
                int limit=g.Rt.UnboxInt(C(best,"getRight","()Ljava/lang/Object;"));
                if(none<0 || none>limit){
                    var plan=g.New("java/util/HashMap","(Ljava/util/Map;)V",C(best,"getLeft","()Ljava/lang/Object;"));
                    void Set(JValue card,JValue target)=>C(plan,"put","(Ljava/lang/Object;Ljava/lang/Object;)Ljava/lang/Object;",card,target);
                    bool Fits(){int n=Violations(plan);return n>=0 && n<=limit;}
                    foreach(var body in bodies){
                        var target=C(plan,"remove","(Ljava/lang/Object;)Ljava/lang/Object;",body);
                        if(target.Reference==null)continue;
                        if(Fits())continue; // This member of Forge's witness is optional.
                        var options=pairs.Where(p=>ReferenceEquals(p.Body.Reference,body.Reference)).ToArray();
                        var valid=options.Where(p=>{Set(body,p.Target);return Fits();}).ToArray();
                        C(plan,"remove","(Ljava/lang/Object;)Ljava/lang/Object;",body);
                        // A requirement to supply a companion or reach a quota
                        // can be met by different creatures. Leave that choice
                        // to the follow-up menu instead of forcing the witness.
                        bool replaceable=false;
                        foreach(var p in pairs){
                            if(ReferenceEquals(p.Body.Reference,body.Reference) ||
                               C(plan,"containsKey","(Ljava/lang/Object;)Z",p.Body).Int!=0)continue;
                            Set(p.Body,p.Target);
                            replaceable=Fits();
                            C(plan,"remove","(Ljava/lang/Object;)Ljava/lang/Object;",p.Body);
                            if(replaceable)break;
                        }
                        if(replaceable){Set(body,target);continue;}
                        if(valid.Length==0)throw new HostDecisionGap("no legal required attack target");
                        var choices=valid.Select(p=>TrainingLabel(seat,p.Body)+"->"+TrainingLabel(seat,p.Target)).ToArray();
                        int preferred=Array.FindIndex(valid,p=>Seat(p.Target)==1-seat);
                        int pick=TrainingAsk(seat,"declareAttackers","DeclareAttackers",choices,1,1,[Math.Max(0,preferred)])[0];
                        var edge=valid[pick];
                        Set(body,edge.Target);
                        attackers.Add(body.Reference!);
                        declaration.Add((body,edge.Target));
                        required=Math.Max(required,edge.Minimum);
                    }
                    pairs.RemoveAll(p=>attackers.Contains(p.Body.Reference!));
                    foreach(var (card,destination) in declaration)
                        C(empty,"put","(Ljava/lang/Object;Ljava/lang/Object;)Ljava/lang/Object;",card,destination);
                    int now=Violations(empty);
                    if(now<0 || now>limit)required=Math.Max(required,attackers.Count+1);
                }
            }
        }
        if(attackers.Count==0 || pairs.Count>0)do {
            var labels=pairs.Select(x=>TrainingLabel(seat,x.Body)+"->"+TrainingLabel(seat,x.Target)).ToArray();
            var suggested=Enumerable.Range(0,pairs.Count).Where(i=>Seat(pairs[i].Target)==1-seat).ToArray();
            // A partial selection that needs partners opens a required follow-up.
            // Do not silently add or remove an attacking creature.
            int minimum=required>attackers.Count?1:0;
            if(minimum>0 && suggested.Length==0)suggested=[0];
            var picks=TrainingAsk(seat,"declareAttackers","DeclareAttackers",labels,minimum,labels.Length,suggested);
            foreach(int index in picks){
                var (body,target,need)=pairs[index];
                if(!attackers.Add(body.Reference!))throw new HostDecisionGap("illegal duplicate attacker");
                declaration.Add((body,target));
                required=Math.Max(required,need);
            }
            pairs.RemoveAll(p=>attackers.Contains(p.Body.Reference!));
        } while(attackers.Count<required);
        C(combat,"clearAttackers","()V");
        foreach(var (body,target) in declaration)
            C(combat,"addAttacker","("+BotCard+"Lforge/game/GameEntity;)V",body,target);
        if(!AttackDeclarationFits(seat,combat))
            throw new HostDecisionGap("illegal combat declaration");
    }

    // One transaction per declaration. The actor adds one edge or closes the
    // current attacker. Never publish an intermediate illegal single block to
    // Forge as a completed declaration. Query the live abilities, not card names.
    void TrainingBlocks(int seat,JValue combat,JValue[] bodies)
    {
        var defender=g.Players[seat];
        var targets=Items(C(combat,"getAttackers","()Lforge/game/card/CardCollection;"));
        foreach(var b in bodies)C(combat,"removeFromCombat","("+BotCard+")V",b);
        var committed=new HashSet<JObject>();
        var company=bodies.ToDictionary(b=>b.Reference!,b=>TrainingCompany(b,false));
        int companyNeeded=0;
        int cap=S("forge/game/staticability/StaticAbilityBlockRestrict","blockRestrictNum",
                  "("+BotPlayer+")I",defender).Int;
        int Choose(string[] options)=>TrainingAsk(seat,"declareBlockers","DeclareBlockers",
                                                 options,1,1,[0])[0];
        if(targets.Length==0)Choose(["pass"]);
        bool CanAssign(JValue attacker,JValue blocker)=>
            S(CombatUtil,"canBlock","("+BotCard+BotCard+CombatObject+")Z",attacker,blocker,combat).Int!=0;
        for(int at=0;at<targets.Length;at++){
            var target=targets[at];
            int minimum=MinimumBlockers(target,defender);
            var group=new HashSet<JObject>();
            bool Fits(int count)=>S(CombatUtil,"canAttackerBeBlockedWithAmount",
                "("+BotCard+"I"+BotPlayer+")Z",target,JValue.I(count),defender).Int!=0;
            bool Eligible(JValue b)=>!group.Contains(b.Reference!) &&
                (committed.Count<cap || committed.Contains(b.Reference!)) && CanAssign(target,b);
            // A creature that cannot block alone can still block a different
            // attacker from its partner. Look for a legal continuation of this
            // prefix using distinct bodies, respecting menace, evasion and caps.
            // No speculative add/remove calls or mutation of the live combat.
            bool HasCompany(JValue next,bool close)
            {
                int need=companyNeeded;
                var used=new HashSet<JObject>(committed);
                if(!close){
                    used.Add(next.Reference!);
                    need=Math.Max(need,company[next.Reference!]);
                }
                if(used.Count>=need)return true;
                if(need>cap || need>bodies.Length)return false;
                bool Complete(int i,int start,int edges,int goal)
                {
                    if(i==targets.Length || goal>cap || goal>bodies.Length)return false;
                    bool enough=edges==0 || S(CombatUtil,"canAttackerBeBlockedWithAmount",
                        "("+BotCard+"I"+BotPlayer+")Z",targets[i],JValue.I(edges),defender).Int!=0;
                    if(enough && used.Count>=goal)return true;
                    if(enough && Complete(i+1,0,0,goal))return true;
                    if(used.Count>=cap)return false;
                    for(int j=start;j<bodies.Length;j++){
                        var body=bodies[j];
                        if(used.Contains(body.Reference!) || !CanAssign(targets[i],body))continue;
                        used.Add(body.Reference!);
                        if(Complete(i,j+1,edges+1,Math.Max(goal,company[body.Reference!])))return true;
                        used.Remove(body.Reference!);
                    }
                    return false;
                }
                return close?Complete(at+1,0,0,need):Complete(at,0,group.Count+1,need);
            }
            // C0515.validateBlocks checks this obligation on the live, joint
            // declaration. A lure can be satisfied by ANY eligible blocker.
            // Re-evaluate after each edge, so satisfying a single-block lure
            // releases the other blockers; never force a particular candidate.
            bool LastOpportunity(JValue b)
            {
                if(S(CombatUtil,"mustBlockAnAttacker",
                     "("+BotCard+CombatObject+"Ljava/util/List;)Z",b,combat,default(JValue)).Int==0)
                    return false;
                for(int i=at+1;i<targets.Length;i++)
                    if(CanAssign(targets[i],b))return false;
                return true;
            }
            while(true){
                var legal=bodies.Where(Eligible).ToArray();
                if(committed.Count<3)
                    legal=legal.Where(b=>Math.Max(companyNeeded,company[b.Reference!])<=committed.Count+1 ||
                                         HasCompany(b,false)).ToArray();
                var labels=new List<string>();
                // 'pass' after an edge commits that attacker's entire group.
                // In particular it is absent after the first edge of a double block.
                bool canClose=group.Count==0 || (group.Count>=minimum && Fits(group.Count));
                if(canClose && companyNeeded>committed.Count)canClose=HasCompany(default,true);
                int required=Math.Max(1,minimum-group.Count);
                // Forge permits special creatures to block more than one attacker.
                // Those already committed do not consume a new global blocker slot.
                int reusable=legal.Count(b=>committed.Contains(b.Reference!));
                int available=reusable+Math.Min(legal.Length-reusable,Math.Max(0,cap-committed.Count));
                bool canExtend=available>=required && Fits(group.Count+required);
                if(canClose && canExtend && legal.Any(LastOpportunity))canClose=false;
                if(canClose)labels.Add("pass");
                if(canExtend){
                    var to=TrainingLabel(seat,target);
                    foreach(var b in legal)
                        labels.Add(TrainingLabel(seat,b)+"->"+to);
                }
                if(labels.Count==0)throw new HostDecisionGap("no legal continuation for block group");
                int selected=Choose(labels.ToArray());
                if(canClose && selected==0)break;
                var next=legal[selected-(canClose?1:0)];
                if(!Eligible(next) || !group.Add(next.Reference!))
                    throw new HostDecisionGap("illegal block edge");
                C(combat,"addBlocker","("+BotCard+BotCard+")V",target,next);
                committed.Add(next.Reference!);
                companyNeeded=Math.Max(companyNeeded,company[next.Reference!]);
            }
        }
        var error=S(CombatUtil,"validateBlocks","("+CombatObject+BotPlayer+")Ljava/lang/String;",
                    combat,defender);
        if(error.Reference!=null)
            throw new HostDecisionGap("invalid joint block declaration: "+OptionalText(error));
    }
}
