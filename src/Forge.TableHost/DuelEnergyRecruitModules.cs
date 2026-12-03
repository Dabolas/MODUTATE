using Planeswalker.ForgeAot;

public sealed partial class HeadlessMatch
{
    public const string EnergyModuleName="聚能模组";
    public const string EnergyModuleRules="每当你获得一个或多个能量指示物时，你额外获得一个能量指示物。";
    public const string RecruitModuleName="招募模组";
    public const string RecruitModuleRules="对局开始时，随机将你牌库中一张法术力值不大于1的生物牌置入战场。";

    void InstallEnergyModule(int seat)
    {
        const string replacementType="Lforge/game/replacement/ReplacementEffect;";
        var host=CreateModuleEffect(EnergyModuleName,EnergyModuleRules,seat);
        C(host,"setSVar","(Ljava/lang/String;Ljava/lang/String;)V",g.S("EnergyBonus"),
            g.S("DB$ ReplaceCounter | ValidCounterType$ ENERGY | ChooseCounter$ True | Amount$ ReplaceCount$CounterNum/Plus.1"));
        var replacement=S("forge/game/replacement/ReplacementHandler","parseReplacement","(Ljava/lang/String;"+BotCard+"Z)"+replacementType,
            g.S("Event$ AddCounter | ActiveZones$ Command | ValidPlayer$ You | ValidCounterType$ ENERGY | ReplaceWith$ EnergyBonus | Description$ "+EnergyModuleRules),
            host,JValue.I(1));
        C(host,"addReplacementEffect","("+replacementType+")"+replacementType,replacement);
        C(g.Zone(seat,"Command"),"add","("+BotCard+")V",host);
    }

    void InstallRecruitModule(int seat)
    {
        const string triggerType="Lforge/game/trigger/Trigger;";
        var host=CreateModuleEffect(RecruitModuleName,RecruitModuleRules,seat);
        var ability=OpeningAbility(host,"DB$ ChangeZone | DefinedPlayer$ You | ChangeType$ Creature.cmcLE1"+
            " | Origin$ Library | Destination$ Battlefield | Hidden$ True | AtRandom$ True | NoShuffle$ True"+
            " | Mandatory$ True | NoLooking$ True",seat);
        var trigger=S("forge/game/trigger/TriggerHandler","parseTrigger","(Ljava/lang/String;"+BotCard+"Z)"+triggerType,
            g.S("Mode$ NewGame | TriggerZones$ Command | TriggerDescription$ "+RecruitModuleRules),host,JValue.I(1));
        C(trigger,"setOverridingAbility","(Lforge/game/spellability/SpellAbility;)V",ability);
        C(host,"addTrigger","("+triggerType+")"+triggerType,trigger);
        C(g.Zone(seat,"Command"),"add","("+BotCard+")V",host);
    }
}
