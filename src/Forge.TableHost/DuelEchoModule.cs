using Planeswalker.ForgeAot;

public sealed partial class HeadlessMatch
{
    const string EchoModuleName="复咏模组";
    const string EchoModuleRules="每场对局，当你施放第一张瞬间或法术咒语时，复制该咒语。你可以为复制品选择新的目标。";

    void InstallEchoModule(int seat)
    {
        const string triggerType="Lforge/game/trigger/Trigger;";
        var host=CreateModuleEffect(EchoModuleName,EchoModuleRules,seat);
        var copy=OpeningAbility(host,"DB$ CopySpellAbility | Defined$ TriggeredSpellAbility | MayChooseTarget$ True",seat);
        var trigger=S("forge/game/trigger/TriggerHandler","parseTrigger","(Ljava/lang/String;"+BotCard+"Z)"+triggerType,
            g.S("Mode$ SpellCast | TriggerZones$ Command | ValidCard$ Instant,Sorcery | ValidActivatingPlayer$ You | GameActivationLimit$ 1 | TriggerDescription$ "+EchoModuleRules),host,JValue.I(1));
        C(trigger,"setOverridingAbility","("+SpellObject+")V",copy);
        C(host,"addTrigger","("+triggerType+")"+triggerType,trigger);
        C(g.Zone(seat,"Command"),"add","("+BotCard+")V",host);
    }
}
