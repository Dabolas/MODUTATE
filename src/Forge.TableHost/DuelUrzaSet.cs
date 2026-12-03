using Planeswalker.ForgeAot;
using Planeswalker.TableHost;

public sealed partial class HeadlessMatch
{
    static readonly string[] UrzaRelics={"Glasses of Urza","Urza's Bauble","Urza's Chalice"};
    const string UrzaActiveTurns="UrzaModuleActiveTurns";
    readonly UrzaChips[] urzaChips;

    void BindUrzaTurnCount()
    {
        const string owner="forge/game/ability/AbilityUtils",name="calculateAmount";
        const string descriptor="(Lforge/game/card/Card;Ljava/lang/String;Lforge/game/CardTraitBase;)I";
        var original=g.Rt.Program.Classes[owner].Methods[name+descriptor];
        g.Rt.Bind(owner,name,descriptor,(_,receiver,args)=>{
            if(args[1].Reference==null||g.Rt.StringValue(args[1])!=UrzaActiveTurns)
                return JHostResult.Schedule(new JFrame(original,receiver,args));
            var active=C(g.Phase,"getPlayerTurn","()"+BotPlayer);
            return JHostResult.Complete(active.Reference==null?JValue.I(0):C(active,"getTurn","()I"));
        });
    }

    void InstallUrzaEffects(int seat,UrzaChips chips)
    {
        if((chips&UrzaChips.Head)!=0){
            var host=CreateModuleEffect(UrzaSet.HeadName,UrzaSet.HeadRules,seat);
            C(host,"setSVar","(Ljava/lang/String;Ljava/lang/String;)V",g.S("UrzaDiscount"),
                g.S("Mode$ ReduceCost | Type$ Spell | ValidCard$ Artifact,Instant,Sorcery | Activator$ You | Amount$ 2 | Description$ "+UrzaSet.HeadRules));
            ResolveOpeningAbility(OpeningAbility(host,"DB$ Effect | StaticAbilities$ UrzaDiscount | ForgetOnCast$ Artifact.YouCtrl,Instant.YouCtrl,Sorcery.YouCtrl | Duration$ Permanent",seat));
        }
        if((chips&UrzaChips.Body)!=0){
            const string replacementType="Lforge/game/replacement/ReplacementEffect;";
            var host=CreateModuleEffect(UrzaSet.BodyName,UrzaSet.BodyRules,seat);
            var replace=S("forge/game/replacement/ReplacementHandler","parseReplacement","(Ljava/lang/String;"+BotCard+"Z)"+replacementType,
                g.S("Event$ DamageDone | ActiveZones$ Command | ValidTarget$ You | Prevent$ True | PlayerTurn$ Opponent | CheckSVar$ "+UrzaActiveTurns+" | SVarCompare$ EQ1 | Description$ "+UrzaSet.BodyRules),host,JValue.I(0));
            C(host,"addReplacementEffect","("+replacementType+")"+replacementType,replace);
            C(g.Zone(seat,"Command"),"add","("+BotCard+")V",host);
        }
    }

    void GrantUrzaOpeningCards(int seat,UrzaChips chips)
    {
        int count=UrzaSet.Count(chips);
        if((chips&UrzaChips.Device)!=0){
            int index=(int)(((ulong)Seed^(ulong)seat*0x9E3779B97F4A7C15UL)% (uint)UrzaRelics.Length);
            g.Card(UrzaRelics[index],seat,"Hand");
        }
        if(count>=2){
            var effect=CreateModuleEffect("克撒之","将克撒传置入战场。",seat);
            var ability=OpeningAbility(effect,"DB$ ChangeZone | Destination$ Battlefield",seat);
            MoveOpeningStake(g.Card("Urza's Saga",seat),seat,"Battlefield",ability);
        }
        if(count==3){
            var source=catalogue.GetCard("Urza, Lord Protector");
            g.CardFromAlternateFace(source,"Urza, Planeswalker","3",seat,"Hand");
        }
    }
}
