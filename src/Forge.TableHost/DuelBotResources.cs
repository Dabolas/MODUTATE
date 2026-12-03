using Planeswalker.ForgeAot;

public sealed partial class HeadlessMatch
{
    bool IsReactiveShield(JValue ability,string api)=>api=="Pump"&&B(ability,"isActivatedAbility")&&B(ability,"usesTargeting")&&
        GrantsTargetShield(ability)&&BotParameter(ability,"NumAtt").Length==0&&BotParameter(ability,"NumDef").Length==0&&
        C(ability,"getSubAbility","()Lforge/game/spellability/AbilitySub;").Reference==null;

    bool GrantsTargetShield(JValue ability)=>BotParameter(ability,"KW").Split('&').Any(keyword=>keyword.Trim() is "Hexproof" or "Shroud");

    JValue BotShieldTarget(JValue[] legal,int seat)
    {
        const string abilityType="Lforge/game/spellability/SpellAbility;";
        var candidates=legal.Where(card=>BotIsCard(card)&&BotOwns(card,seat)&&!BotKeyword(card,"Shroud"))
            .Select(card=>card.Reference!).ToHashSet();
        JValue best=default;
        int bestValue=int.MinValue;
        // Stack order matters. A friendly shield already above a threat makes
        // another activation wasteful, but a new removal spell can respond to it.
        foreach(var item in Items(g.Stack)){
            if(candidates.Count==0)break;
            var ability=C(item,"getSpellAbility","()"+abilityType);
            bool friendly=FriendlySeat(C(ability,"getActivatingPlayer","()"+BotPlayer),seat);
            for(var part=ability;part.Reference!=null;part=C(part,"getSubAbility","()Lforge/game/spellability/AbilitySub;")){
                if(!B(part,"usesTargeting"))continue;
                string api=BotApi(part);
                if(friendly&&(!(api is "Pump" or "Protection")||!GrantsTargetShield(part)))continue;
                foreach(var target in Items(C(part,"getTargets","()Lforge/game/spellability/TargetChoices;"))){
                    if(target.Reference==null||!candidates.Contains(target.Reference))continue;
                    if(friendly){candidates.Remove(target.Reference);continue;}
                    if(!BotThreatensWithTarget(part,api,target))continue;
                    candidates.Remove(target.Reference);
                    int value=BotPermanentValue(target);
                    if(value>bestValue){best=target;bestValue=value;}
                }
            }
        }
        return best;
    }

    bool BotThreatensWithTarget(JValue ability,string api,JValue target)=>api switch
    {
        "Destroy"=>!BotKeyword(target,"Indestructible"),
        "GainControl"=>true,
        "ChangeZone"=>BotParameter(ability,"Origin").Contains("Battlefield",StringComparison.Ordinal),
        "DealDamage"=>!BotKeyword(target,"Indestructible")&&BotNumericParameter(ability,"NumDmg")>=BotHealth(target),
        "Pump"=>-BotNumericParameter(ability,"NumDef")>=BotHealth(target),
        _=>false
    };

    int BotNumericParameter(JValue ability,string param)
    {
        const string text="Ljava/lang/String;", trait="Lforge/game/CardTraitBase;";
        string expression=BotParameter(ability,param);
        if(expression.Length==0)return 0;
        var source=C(ability,"getHostCard","()"+BotCard);
        return S("forge/game/ability/AbilityUtils","calculateAmount","("+BotCard+text+trait+")I",source,g.S(expression),ability).Int;
    }

    IEnumerable<JValue> BotSacrificeOrder(JValue[] legal,JValue[] battlefield)
    {
        int lands=battlefield.Count(card=>B(card,"isLand"));
        int nonlands=battlefield.Length-lands;
        return legal.OrderBy(card=>BotSacrificeValue(card,lands,nonlands));
    }

    int BotSacrificeValue(JValue card,int lands,int nonlands)
    {
        if(B(card,"isLand"))return 18+Math.Max(0,5-lands)*9;
        int value=BotPermanentValue(card);
        return (B(card,"isToken")?Math.Max(3,value/3):8+value)+5*Math.Max(0,4-nonlands);
    }

    bool BotAllowsLifeActivation(JValue ability,JValue[] parts,int seat)
    {
        if(HumanSeat(seat)||!parts.Any(part=>part.Reference?.ClassName=="forge/game/cost/CostPayLife")||
            !B(ability,"isActivatedAbility")||B(ability,"isManaAbility"))return true;
        const int lifeReserve=8;
        const string spellAbility="Lforge/game/spellability/SpellAbility;";
        long payment=parts.Where(part=>part.Reference?.ClassName=="forge/game/cost/CostPayLife")
            .Sum(part=>(long)C(part,"getAbilityAmount","("+spellAbility+")I",ability).Int);
        if(payment<=0)return true;
        // In Archenemy, getLife already reports the team's shared total.
        if(g.Life(seat)-payment<lifeReserve||C(ability,"getActivationsThisTurn","()I").Int>0)return false;

        // A stand-alone +1/+1 counter has little immediate value outside a fight.
        if(BotApi(ability)!="PutCounter"||BotParameter(ability,"CounterType")!="P1P1"||
            C(ability,"getSubAbility","()Lforge/game/spellability/AbilitySub;").Reference!=null)return true;
        string phase=g.Rt.InspectEnumName(C(g.Phase,"getPhase","()Lforge/game/phase/PhaseType;"))??"";
        if(phase is not ("COMBAT_DECLARE_BLOCKERS" or "COMBAT_FIRST_STRIKE_DAMAGE"))return false;
        var combat=C(g.Game,"getCombat","()Lforge/game/combat/Combat;");
        return combat.Reference!=null&&Items(C(ability,"getTargets","()Lforge/game/spellability/TargetChoices;")).Any(target=>
            BotIsCard(target)&&FriendlySeat(C(target,"getController","()"+BotPlayer),seat)&&
            (C(combat,"isAttacking","("+BotCard+")Z",target).Int!=0||C(combat,"isBlocking","("+BotCard+")Z",target).Int!=0));
    }

    int BotActivationSacrificeCost(JValue ability,int seat)
    {
        if(!B(ability,"isActivatedAbility"))return 0;
        var cost=C(ability,"getPayCosts","()Lforge/game/cost/Cost;");
        if(cost.Reference==null)return 0;
        var resourceParts=Items(C(cost,"getCostParts","()Ljava/util/List;")).Where(part=>
            g.Rt.IsInstance(part.Reference!,"forge/game/cost/CostSacrifice")&&!B(part,"payCostFromSource")&&
            OptionalText(C(part,"getType","()Ljava/lang/String;"))!="OriginalHost").ToArray();
        if(resourceParts.Length==0)return 0;
        string api=BotApi(ability);
        if(api is "Scry" or "Surveil"&&
            C(ability,"getSubAbility","()Lforge/game/spellability/AbilitySub;").Reference==null)return int.MaxValue;
        if(api=="DealDamage"){
            var targets=Items(C(ability,"getTargets","()Lforge/game/spellability/TargetChoices;"));
            if(targets.Length==1&&Seat(targets[0])>=0){
                int health=C(targets[0],"getLife","()I").Int;
                foreach(var item in Items(g.Stack)){
                    var pending=C(item,"getSpellAbility","()Lforge/game/spellability/SpellAbility;");
                    if(BotApi(pending)!="DealDamage"||B(pending,"isDividedAsYouChoose")||
                        !FriendlySeat(C(pending,"getActivatingPlayer","()"+BotPlayer),seat))continue;
                    if(Items(C(pending,"getTargets","()Lforge/game/spellability/TargetChoices;")).Any(target=>ReferenceEquals(target.Reference,targets[0].Reference)))
                        health-=Math.Max(0,BotNumericParameter(pending,"NumDmg"));
                    if(health<=0)return int.MaxValue;
                }
            }
        }
        var payer=g.Players[seat];
        var field=C(payer,"getCardsIn","(Lforge/game/zone/ZoneType;)Lforge/game/card/CardCollectionView;",g.Enum("forge/game/zone/ZoneType","Battlefield"));
        var battlefield=Items(field);
        int lands=battlefield.Count(card=>B(card,"isLand"));
        int nonlands=battlefield.Length-lands;
        int budget=0;
        foreach(var part in resourceParts){
            var candidates=ValidCostCards(part,ability,payer,field).Where(card=>
                C(card,"canBeSacrificedBy","(Lforge/game/spellability/SpellAbility;Z)Z",ability,JValue.I(0)).Int!=0).ToArray();
            int needed=OptionalText(C(part,"getAmount","()Ljava/lang/String;"))=="All"?candidates.Length:
                C(part,"getAbilityAmount","(Lforge/game/spellability/SpellAbility;)I",ability).Int;
            budget+=candidates.Select(card=>BotSacrificeValue(card,lands,nonlands)).OrderBy(value=>value).Take(needed).Sum();
        }
        return budget;
    }
}
