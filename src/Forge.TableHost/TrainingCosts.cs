using Planeswalker.ForgeAot;

public sealed partial class HeadlessMatch
{
    HashSet<JObject>? trainingReservedTaps;

    bool TrainingReductionMana(JValue due,JValue spell,int seat,IEnumerable<KeyValuePair<JValue,JValue>> selected)
    {
        var previous=trainingReservedTaps;
        try{
            trainingReservedTaps=new HashSet<JObject>(selected.Select(p=>p.Key.Reference!));
            return TrainingPay(due,spell,default,true,false,seat);
        }finally{trainingReservedTaps=previous;}
    }

    // The engine pays mana before some additional tap costs. Quote a legal
    // disjoint set of payment resources first, then commit the mana step
    // using the same reservation. The actual tap cost remains Forge's job.
    bool TrainingPay(JValue due,JValue spell,JValue matrix,bool quote,bool effect,int seat)
    {
        if(effect||!B(spell,"isSpell")||B(due,"isPaid"))
            return PayFromTable(due,spell,matrix,quote,effect,seat);
        var cost=C(spell,"getPayCosts","()"+ManaCostObject);
        if(cost.Reference==null)return PayFromTable(due,spell,matrix,quote,effect,seat);
        var taps=Items(C(cost,"getCostParts","()Ljava/util/List;")).Where(part=>
            g.Rt.IsInstance(part.Reference!,"forge/game/cost/CostTapType")).ToArray();
        if(taps.Length==0)return PayFromTable(due,spell,matrix,quote,effect,seat);
        var host=C(spell,"getHostCard","()"+BotCard);
        var reserve=new List<(JValue[] Options,int Count)>();
        foreach(var tap in taps){
            var type=OptionalText(C(tap,"getType","()Ljava/lang/String;"));
            if(type.Contains("+withTotalPowerGE")||type.Contains(".sharesCreatureTypeWith")||
               type=="OriginalHost"||OptionalText(C(tap,"getAmount","()Ljava/lang/String;"))=="Any")
                throw new HostDecisionGap("compound tap-mana reservation requires constrained subset");
            int count=C(tap,"getAbilityAmount","(Lforge/game/spellability/SpellAbility;)I",spell).Int;
            var choices=TapCostCandidates(tap,spell,g.Players[seat],host,type);
            if(count<0||count>choices.Length)return false;
            reserve.Add((choices,count));
        }
        var previous=trainingReservedTaps;
        var locked=previous==null?new HashSet<JObject>():new HashSet<JObject>(previous);
        bool Search(int part,int start,int count){
            if(part==reserve.Count){
                if(!PayFromTable(due,spell,matrix,true,effect,seat))return false;
                return true;
            }
            if(count==0)return Search(part+1,0,part+1<reserve.Count?reserve[part+1].Count:0);
            var cards=reserve[part].Options;
            for(int i=start;i<=cards.Length-count;i++){
                if(!locked.Add(cards[i].Reference!))continue;
                if(Search(part,i+1,count-1))return true;
                locked.Remove(cards[i].Reference!);
            }
            return false;
        }
        try{
            trainingReservedTaps=locked;
            if(!Search(0,0,reserve[0].Count))return false;
            return quote || PayFromTable(due,spell,matrix,false,effect,seat);
        }finally{trainingReservedTaps=previous;}
    }

    static bool TrainingTargetedDamage(int seat,int active,string mode,int[] payers)=>
        (uint)seat<=1 && active==1-seat && mode=="Targeted" && payers.Length==1 && payers[0]==seat;

    // The set of public targets can itself contain a source of a targeting
    // surcharge. The rule engine remains responsible for applicability and cost.
    static bool TrainingNeedsTargetQuote(bool hostRaises,JValue[] options,
        Func<JValue,bool> inPlay,Func<JValue,bool> hasTargetRaise)=>
        hostRaises || options.Any(card=>inPlay(card) && hasTargetRaise(card));

    // A target-sensitive raise must be priced twice: while offering the
    // spell and while presenting its real targets. Keep cheap alternatives.
    JValue[] TrainingAffordableTargets(JValue spell,JValue[] options,int remaining)=>
        TrainingTargetQuote(spell,spell,options,remaining);

    // A modal spell prices the root spell, but its chosen mode owns the targets.
    // Probe only a single non-repeated mode. Other modal chains retain their normal quote.
    bool SingleCharm(JValue spell)=>BotApi(spell)=="Charm" &&
        BotParameter(spell,"CharmNum") is "" or "1" &&
        BotParameter(spell,"MinCharmNum") is "" or "1" &&
        BotParameter(spell,"CanRepeatModes")=="" && BotParameter(spell,"Pawprint")=="";

    JValue[] TrainingModalTargets(JValue spell,JValue mode,JValue[] options)=>
        SingleCharm(spell)?TrainingTargetQuote(spell,mode,options):options;

    JValue[] TrainingSingleModes(JValue spell,JValue[] legal)
    {
        if(!B(spell,"isSpell")||B(spell,"isCopied")||!SingleCharm(spell)||HasModeCosts(spell,legal))
            return legal;
        bool Eligible(JValue mode){
            if(!B(mode,"usesTargeting") || C(mode,"getMinTargets","()I").Int!=1 ||
               C(mode,"getMaxTargets","()I").Int!=1 || B(mode,"isDividedAsYouChoose"))return true;
            var host=C(spell,"getHostCard","()Lforge/game/card/Card;");
            var copy=C(spell,"copy","(Lforge/game/card/Card;Z)Lforge/game/spellability/SpellAbility;",host,JValue.I(1));
            C(copy,"setSubAbility","(Lforge/game/spellability/AbilitySub;)V",default(JValue));
            S("forge/game/ability/effects/CharmEffect","chainAbilities",
                "(Lforge/game/spellability/SpellAbility;Ljava/util/List;)V",copy,g.Rt.ListOf([mode]));
            return SelectTargets(copy);
        }
        JValue[] Filter()=>legal.Where(Eligible).ToArray();
        return checkingActions?Filter():CastingProbe(Filter);
    }

    JValue[] TrainingTargetQuote(JValue spell,JValue targetOwner,JValue[] options,int remaining=1)
    {
        var host=C(spell,"getHostCard","()"+BotCard);
        bool TargetRaise(JValue source)=>Items(C(source,"getStaticAbilities","()Lforge/util/collect/FCollectionView;")).Any(s=>
            C(s,"checkMode","(Lforge/game/staticability/StaticAbilityMode;)Z",
              g.Enum("forge/game/staticability/StaticAbilityMode","RaiseCost")).Int!=0 &&
            C(s,"hasParam","(Ljava/lang/String;)Z",g.S("ValidTarget")).Int!=0);
        if(!TrainingNeedsTargetQuote(TargetRaise(host),options,
            item=>BotIsCard(item)&&B(item,"isInPlay")&&!B(item,"isFaceDown"),TargetRaise))return options;
        int seat=Seat(C(spell,"getActivatingPlayer","()"+BotPlayer));
        if(seat is <0 or >1)throw new HostDecisionGap("missing payer for costed targets");
        var targets=C(targetOwner,"getTargets","()Lforge/game/spellability/TargetChoices;");
        bool Fund(JValue candidate,int left){
            if(C(targets,"add","(Lforge/game/GameObject;)Z",candidate).Int==0)return false;
            try{
                // For a fixed pair the first target needs an affordable legal
                // completion. Quote the entire pair, including both surcharges,
                // and leave the real target selection to the player.
                if(left==1)return CanFundVariant(spell,seat);
                return options.Any(next=>!ReferenceEquals(candidate.Reference,next.Reference) &&
                    (g.Rt.IsInstance(next.Reference!,"forge/game/spellability/SpellAbility")
                        ?C(targetOwner,"canTargetSpellAbility","(Lforge/game/spellability/SpellAbility;)Z",next)
                        :C(targetOwner,"canTarget","(Lforge/game/GameObject;)Z",next)).Int!=0 &&
                    Fund(next,left-1));
            }
            finally{
                if(C(targets,"remove","(Ljava/lang/Object;)Z",candidate).Int==0)
                    throw new HostDecisionGap("costed target rollback failed");
            }
        }
        JValue[] Quote()=>options.Where(c=>Fund(c,remaining)).ToArray();
        return checkingActions?Quote():CastingProbe(Quote);
    }

    KeyValuePair<JValue,JValue>[] TrainingReductionPlan(int seat,KeyValuePair<JValue,JValue>[][] plans)
    {
        if(checkingActions||plans.Length==1)return plans[0];
        string LabelPlan(KeyValuePair<JValue,JValue>[] plan)=>plan.Length==0?"mana only":
            string.Join(";",plan.Select(item=>TrainingCardLabel(seat,item.Key)+"="+g.Rt.InspectEnumName(item.Value)));
        var menu=plans.Select(LabelPlan).ToArray();
        return plans[TrainingAsk(seat,"chooseCardsForConvokeOrImprovise","PayCosts",menu,1,1,[0])[0]];
    }

    int TrainingForageMode(JValue payer,string[] options)
    {
        int seat=Seat(payer);
        if(seat is <0 or >1 || options.Length==0)throw new HostDecisionGap("invalid forage seat/domain");
        if(checkingActions)return 0; // dry quote only, no policy/RNG/ledger advancement
        return TrainingAsk(seat,"CostForage","PayCosts",options,1,1,[0])[0];
    }

    JValue TrainingCostCards(int seat,JValue[] args)
    {
        var legal=Items(args[0]);
        int count=args[3].Int;
        if(count<0||args[4].Int is <0 or >1)throw new HostDecisionGap("invalid chooseCardsForCost bounds");
        if(count>legal.Length)return default;
        if(legal.Any(x=>x.Reference==null || !g.Rt.IsInstance(x.Reference,"forge/game/card/Card")) ||
                legal.Select(x=>x.Reference).Distinct().Count()!=legal.Length)
            throw new HostDecisionGap("invalid chooseCardsForCost domain");
        // Optional means null OR exactly count distinct offers. A [0,count]
        // menu would allow underpayment. Labels use the existing visibility gate.
        if(args[4].Int!=0 && TrainingAsk(seat,"chooseCardsForCost","Confirm",["no","yes"],1,1,[1])[0]==0)
            return default;
        var labels=legal.Select(c=>"cost:"+TrainingCardLabel(seat,c)).ToArray();
        var selected=TrainingAsk(seat,"chooseCardsForCost","PayCosts",labels,count,count,Enumerable.Range(0,count).ToArray());
        return Cards(selected.Select(i=>legal[i]));
    }
}
