using Planeswalker.ForgeAot;

public sealed partial class HeadlessMatch
{
    public const string FearName="恐惧之形模组",MindLordName="夺心魔之主模组";
    public const string FearRules="每当一个惊惧兽在你的操控下进战场时，每位对手各从其牌库顶放逐三张牌。";
    public const string MindLordRules="由你操控的惊惧兽具有威慑和系命。";

    void InstallFearModule(int seat)
    {
        const string triggerType="Lforge/game/trigger/Trigger;";
        var host=CreateModuleEffect(FearName,FearRules,seat);
        var ability=OpeningAbility(host,"DB$ Dig | Defined$ Opponent | DigNum$ 3 | ChangeNum$ All | DestinationZone$ Exile",seat);
        var trigger=S("forge/game/trigger/TriggerHandler","parseTrigger","(Ljava/lang/String;"+BotCard+"Z)"+triggerType,
            g.S("Mode$ ChangesZone | Destination$ Battlefield | ValidCard$ Horror.YouCtrl | TriggerZones$ Command | TriggerDescription$ "+FearRules),host,JValue.I(1));
        C(trigger,"setOverridingAbility","("+SpellObject+")V",ability);
        C(host,"addTrigger","("+triggerType+")"+triggerType,trigger);
        C(g.Zone(seat,"Command"),"add","("+BotCard+")V",host);
    }

    void InstallMindLordModule(int seat)
    {
        var host=CreateModuleEffect(MindLordName,MindLordRules,seat);
        C(host,"addStaticAbility","(Ljava/lang/String;)Lforge/game/staticability/StaticAbility;",
            g.S("Mode$ Continuous | EffectZone$ Command | Affected$ Card.Horror+YouCtrl | AddKeyword$ Menace & Lifelink | Description$ "+MindLordRules));
        C(g.Zone(seat,"Command"),"add","("+BotCard+")V",host);
    }
}
