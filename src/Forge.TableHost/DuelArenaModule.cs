using Planeswalker.ForgeAot;

public sealed partial class HeadlessMatch
{
    const string ArenaModuleName="斗技场模组";
    const string ArenaModuleRules="在你的维持开始时，抓一张牌，然后将你牌库的顶牌加入赌注。";
    readonly bool arenaModule;

    void InstallArenaModule()
    {
        const string triggerType="Lforge/game/trigger/Trigger;";
        var host=CreateModuleEffect(ArenaModuleName,ArenaModuleRules);
        var draw=OpeningAbility(host,"DB$ Draw | Defined$ You | NumCards$ 1");
        var ante=OpeningAbility(host,"DB$ ChangeZone | Defined$ TopOfLibrary | Destination$ Ante");
        C(draw,"setSubAbility","(Lforge/game/spellability/AbilitySub;)V",ante);
        var trigger=S("forge/game/trigger/TriggerHandler","parseTrigger","(Ljava/lang/String;"+BotCard+"Z)"+triggerType,
            g.S("Mode$ Phase | Phase$ Upkeep | ValidPlayer$ You | TriggerZones$ Command | TriggerDescription$ "+ArenaModuleRules),host,JValue.I(1));
        C(trigger,"setOverridingAbility","("+SpellObject+")V",draw);
        C(host,"addTrigger","("+triggerType+")"+triggerType,trigger);
        C(g.Zone(0,"Command"),"add","("+BotCard+")V",host);
    }
}
