using Planeswalker.ForgeAot;
using Planeswalker.TableHost;

public sealed partial class HeadlessMatch
{
    readonly ElminsterChips[] elminsterChips;

    void InstallElminsterEffects(int seat,ElminsterChips chips)
    {
        if((chips&ElminsterChips.Crown)!=0){
            var host=ElminsterEffect(ElminsterSet.CrownName,ElminsterSet.CrownRules,seat);
            ElminsterStatic(host,"Mode$ ReduceCost | EffectZone$ Command | ValidCard$ Instant,Sorcery | Type$ Spell | Activator$ You | Amount$ 1");
        }
        if((chips&ElminsterChips.Ring)!=0){
            var host=CreateModuleEffect(ElminsterSet.RingName,ElminsterSet.RingRules,seat);
            C(host,"setSVar","(Ljava/lang/String;Ljava/lang/String;)V",g.S("ElminsterRingPlay"),
                g.S("Mode$ AlternativeCost | ValidSA$ Spell | ValidPlayer$ You | ValidCard$ Enchantment.nonLand"+
                    " | EffectZone$ Command | Cost$ 0"+
                    " | Description$ "+ElminsterSet.RingRules));
            ResolveOpeningAbility(OpeningAbility(host,"DB$ Effect | StaticAbilities$ ElminsterRingPlay"+
                " | ForgetOnCast$ Enchantment.YouCtrl | Duration$ Permanent",seat));
        }
        if((chips&ElminsterChips.Robe)!=0){
            const string replacementType="Lforge/game/replacement/ReplacementEffect;";
            var host=ElminsterEffect(ElminsterSet.RobeName,ElminsterSet.RobeRules,seat);
            C(host,"setSVar","(Ljava/lang/String;Ljava/lang/String;)V",g.S("ElminsterRobeDamage"),g.S("DB$ ReplaceDamage | Amount$ 3"));
            var replacement=S("forge/game/replacement/ReplacementHandler","parseReplacement","(Ljava/lang/String;"+BotCard+"Z)"+replacementType,
                g.S("Event$ DamageDone | ActiveZones$ Command | ValidSource$ Creature,Instant,Sorcery | ValidTarget$ You"+
                    " | ReplaceWith$ ElminsterRobeDamage | PreventionEffect$ True | Description$ "+ElminsterSet.RobeRules),host,JValue.I(1));
            C(host,"addReplacementEffect","("+replacementType+")"+replacementType,replacement);
        }
        if((chips&ElminsterChips.Staff)!=0){
            var host=ElminsterEffect(ElminsterSet.StaffName,ElminsterSet.StaffRules,seat);
            ElminsterStatic(host,"Mode$ ReduceCost | EffectZone$ Command | ValidCard$ Card.IsRemembered | Type$ Spell | Activator$ You | Amount$ 4");
            ElminsterTrigger(host,seat,"Mode$ NewGame",
                "DB$ MakeCard | Conjure$ True | Name$ Elminster's Simulacrum | Zone$ Hand | Defined$ You | RememberMade$ True",
                ElminsterSet.StaffRules);
        }
        if((chips&ElminsterChips.Sword)!=0){
            var host=ElminsterEffect(ElminsterSet.SwordName,ElminsterSet.SwordRules,seat);
            ElminsterTrigger(host,seat,"Mode$ NewGame","DB$ ChangeZone | ValidTgts$ Player | AILogic$ Curse"+
                " | TgtPrompt$ 选择要随机放逐一张手牌的牌手 | Origin$ Hand | Destination$ Exile"+
                " | DefinedPlayer$ Targeted | ChangeNum$ 1 | ChangeType$ Card | Mandatory$ True | Hidden$ True | AlreadyRevealed$ True | AtRandom$ True",
                ElminsterSet.SwordRules);
        }

        int count=ElminsterSet.Count(chips);
        if(count<3)return;
        var rules=C(g.Game,"getRules","()Lforge/game/GameRules;");
        bool commander=C(rules,"hasAppliedVariant","(Lforge/game/GameType;)Z",g.Enum("forge/game/GameType","Commander")).Int!=0;
        if(!commander&&count==3)return;
        var set=ElminsterEffect("伊尔明斯特之",ElminsterSet.SetText(count),seat);
        if(commander)
            ElminsterTrigger(set,seat,"Mode$ Phase | Phase$ End of Turn | ValidPlayer$ You"+
                " | CheckSVar$ Count$YourTurns | SVarCompare$ EQ1 | GameActivationLimit$ 1",
                "DB$ Draw | Defined$ You | NumCards$ 1",ElminsterSet.ThreeRules);
        if(count>=4)
            ElminsterTrigger(set,seat,"Mode$ NewGame","DB$ TakeInitiative | Defined$ You",ElminsterSet.FourRules);
        if(count==5)
            ElminsterTrigger(set,seat,"Mode$ NewGame","DB$ MakeCard | Conjure$ True | Name$ Elminster | Zone$ Battlefield | Defined$ You",
                ElminsterSet.FiveRules);
    }

    JValue ElminsterEffect(string name,string rules,int seat)
    {
        var host=CreateModuleEffect(name,rules,seat);
        C(g.Zone(seat,"Command"),"add","("+BotCard+")V",host);
        return host;
    }

    void ElminsterStatic(JValue host,string script)=>
        C(host,"addStaticAbility","(Ljava/lang/String;)Lforge/game/staticability/StaticAbility;",g.S(script));

    void ElminsterTrigger(JValue host,int seat,string condition,string script,string description)
    {
        const string triggerType="Lforge/game/trigger/Trigger;";
        var trigger=S("forge/game/trigger/TriggerHandler","parseTrigger","(Ljava/lang/String;"+BotCard+"Z)"+triggerType,
            g.S(condition+" | TriggerZones$ Command | TriggerDescription$ "+description),host,JValue.I(1));
        C(trigger,"setOverridingAbility","(Lforge/game/spellability/SpellAbility;)V",OpeningAbility(host,script,seat));
        C(host,"addTrigger","("+triggerType+")"+triggerType,trigger);
    }
}
