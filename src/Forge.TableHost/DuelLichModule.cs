using Planeswalker.ForgeAot;

public sealed partial class HeadlessMatch
{
    const string LichModuleName="巫妖模组";
    const string LichModuleRules="仅在赌注局有效，每局限一次。若你将落败，改为将手牌、坟墓场及你拥有的所有永久物洗入牌库，抓七张，生命设为20，再押注牌库顶的一半（向下取整）。";
    readonly bool lichModule;

    void InstallLichModule()
    {
        const string replacementType="Lforge/game/replacement/ReplacementEffect;";
        const string cardType="Lforge/game/card/Card;";
        var host=CreateModuleEffect(LichModuleName,LichModuleRules);
        var replacement=S("forge/game/replacement/ReplacementHandler","parseReplacement",
            "(Ljava/lang/String;"+cardType+"Z)"+replacementType,
            g.S("Event$ GameLoss | ActiveZones$ Command | ValidPlayer$ You | Description$ "+LichModuleRules),host,JValue.I(0));

        // As with Lich's Mirror, ownership determines which permanents return,
        // including any currently under a different player's control.
        string[] steps={
            "DB$ ChangeZoneAll | ChangeType$ Card.YouOwn | Origin$ Battlefield | Destination$ Library | RandomOrder$ True",
            "DB$ ChangeZoneAll | Defined$ You | Origin$ Hand,Graveyard | Destination$ Library | RandomOrder$ True",
            "DB$ Shuffle | Defined$ You",
            "DB$ Draw | Defined$ You | NumCards$ 7",
            "DB$ SetLife | Defined$ You | LifeAmount$ 20",
            "DB$ ChangeZone | Defined$ Top_StakeCount_OfLibrary | Destination$ Ante"
        };
        var abilities=steps.Select(script=>S("forge/game/ability/AbilityFactory","getAbility",
            "(Ljava/lang/String;"+cardType+")"+SpellObject,g.S(script),host)).ToArray();
        for(int i=1;i<abilities.Length;i++)
            C(abilities[i-1],"setSubAbility","(Lforge/game/spellability/AbilitySub;)V",abilities[i]);
        C(abilities[^1],"setSVar","(Ljava/lang/String;Ljava/lang/String;)V",g.S("StakeCount"),g.S("Count$ValidLibrary Card.YouOwn/HalfDown"));
        C(replacement,"setOverridingAbility","("+SpellObject+")V",abilities[0]);
        C(host,"addReplacementEffect","("+replacementType+")"+replacementType,replacement);
        C(g.Zone(0,"Command"),"add","("+cardType+")V",host);

        const string playWithoutStack="playSpellAbilityNoStack";
        var play=g.Decision(playWithoutStack)!;
        g.SetDecision(playWithoutStack,(controller,args)=>{
            var current=C(args[0],"getReplacementEffect","()"+replacementType);
            if(!ReferenceEquals(current.Reference,replacement.Reference))return play(controller,args);

            // Spend the charge before resolving, including if the reset itself causes another loss.
            C(replacement,"setSuppressed","(Z)V",JValue.I(1));
            int anteBefore=g.Count(0,"Ante");
            var result=play(controller,args);
            lastNotice=$"巫妖模组本局已用尽 · 追加 {g.Count(0,"Ante")-anteBefore} 张赌注";
            pendingProgress=true;
            return result;
        });
    }
}
