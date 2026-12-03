using Planeswalker.Core;
using Planeswalker.ForgeAot;

public sealed partial class HeadlessMatch
{
    readonly bool anteGame,contractModule;
    bool pendingContract,acceptedContract;

    void OfferOpeningContract()
    {
        const string title="下界之契约模组";
        pendingContract=true;
        PublishPrompt(title,(command,ids)=>{
            if(command!="choice"||ids.Length!=1||ids[0] is not (0 or 1))return false;
            acceptedContract=ids[0]==1;
            return true;
        },false,"OK",false);
        View.choice=new ChoiceView{id=revision,kind="confirm",title=title,
            instructions="弃掉手牌，把牌库顶牌加入赌注，然后抓七张牌。",
            min=1,max=1,options=new[]{
                new OptionView{id=1,label="签订契约"},
                new OptionView{id=0,label="保留手牌"}
            }};
    }

    void ApplyOpeningContract()
    {
        var host=CreateModuleEffect("下界之契约模组","弃掉手牌，押注牌库顶牌，然后抓七张牌。");
        JValue Ability(string script)=>S("forge/game/ability/AbilityFactory","getAbility",
            "(Ljava/lang/String;Lforge/game/card/Card;)Lforge/game/spellability/SpellAbility;",g.S(script),host);
        var discard=Ability("DB$ Discard | Mode$ Hand | Defined$ You");
        var ante=Ability("DB$ ChangeZone | Defined$ TopOfLibrary | Origin$ Library | Destination$ Ante");
        var draw=Ability("DB$ Draw | Defined$ You | NumCards$ 7");
        C(discard,"setSubAbility","(Lforge/game/spellability/AbilitySub;)V",ante);
        C(ante,"setSubAbility","(Lforge/game/spellability/AbilitySub;)V",draw);
        C(discard,"setActivatingPlayer","(Lforge/game/player/Player;)V",g.Players[0]);
        S("forge/game/ability/AbilityUtils","resolve","(Lforge/game/spellability/SpellAbility;)V",discard);
    }
}
