using Planeswalker.ForgeAot;

public sealed partial class HeadlessMatch
{
    const string CascadeModuleRules="对局开始时，倾曳3。";

    void InstallCascadeModule()
    {
        var effect=CreateModuleEffect("血辫模组",CascadeModuleRules);
        JValue Ability(string script)=>S("forge/game/ability/AbilityFactory","getAbility",
            "(Ljava/lang/String;Lforge/game/card/Card;)Lforge/game/spellability/SpellAbility;",g.S(script),effect);
        void Then(JValue ability,JValue next)=>C(ability,"setSubAbility","(Lforge/game/spellability/AbilitySub;)V",next);

        var dig=Ability("DB$ DigUntil | Defined$ You | Amount$ 1 | Valid$ Card.nonLand+cmcLT3"+
            " | FoundDestination$ Exile | RevealedDestination$ Exile | ImprintFound$ True | RememberRevealed$ True");
        var move=Ability("DB$ ChangeZoneAll | ChangeType$ Card.IsRemembered,Card.IsImprinted"+
            " | Origin$ Exile | Destination$ Library | RandomOrder$ True | LibraryPosition$ -1");
        // The opening trigger is still resolving when cascade offers the cast.
        // The global time lock forbids casting at that time.
        if(timeLockModule)Then(dig,move);
        else{
            var cast=Ability("DB$ Play | Defined$ Imprinted | WithoutManaCost$ True | Optional$ True | ValidSA$ Spell.cmcLT3");
            Then(dig,cast);
            Then(cast,move);
        }
        Then(move,Ability("DB$ Cleanup | ClearRemembered$ True | ClearImprinted$ True"));
        var keyword=S("forge/game/keyword/Keyword","getInstance","(Ljava/lang/String;)Lforge/game/keyword/KeywordInterface;",g.S("Cascade"));
        C(dig,"setKeyword","(Lforge/game/keyword/KeywordInterface;)V",keyword);
        C(dig,"setIntrinsic","(Z)V",JValue.I(1));

        var trigger=S("forge/game/trigger/TriggerHandler","parseTrigger",
            "(Ljava/lang/String;Lforge/game/card/Card;Z)Lforge/game/trigger/Trigger;",
            g.S("Mode$ NewGame | TriggerZones$ Command | TriggerDescription$ "+CascadeModuleRules),effect,JValue.I(1));
        C(trigger,"setOverridingAbility","(Lforge/game/spellability/SpellAbility;)V",dig);
        C(effect,"addTrigger","(Lforge/game/trigger/Trigger;)Lforge/game/trigger/Trigger;",trigger);
        C(g.Zone(0,"Command"),"add","(Lforge/game/card/Card;)V",effect);
    }
}
