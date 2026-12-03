namespace Planeswalker.TableHost;

[Flags]
public enum ElminsterChips { None=0, Crown=1, Ring=2, Robe=4, Staff=8, Sword=16 }

public static class ElminsterSet
{
    public const string CrownName="伊尔明斯特之冠模组", RingName="伊尔明斯特之戒模组", RobeName="伊尔明斯特之袍模组",
        StaffName="伊尔明斯特之杖模组", SwordName="伊尔明斯特之剑模组";
    public const string CrownRules="你施放的瞬间与法术咒语费用减少{1}。";
    public const string RingRules="你可以不支付法术力费用地施放你本局的第一个结界咒语。";
    public const string RobeRules="如果生物、瞬间或法术将对你造成伤害，防止其中3点。";
    public const string StaffRules="对局开始时，在你的手牌生成一张伊尔明斯特的拟像术。由此模组生成的咒语费用减少{4}。";
    public const string SwordRules="对局开始时，随机放逐目标牌手手牌中的一张牌。";
    public const string ThreeRules="仅在指挥官对局中，在你的第一个回合的结束步骤开始时，你抓一张牌。";
    public const string FourRules="对局开始时，你获得先制。";
    public const string FiveRules="对局开始时，在你的操控下生成一张伊尔明斯特到战场上。";
    public const int Purple=0xC68AFF;
    private const string StartPurple="<color=#C68AFF>", EndColor="</color>";

    public static int Count(ElminsterChips chips)=>
        ((chips&ElminsterChips.Crown)!=0?1:0)+((chips&ElminsterChips.Ring)!=0?1:0)+
        ((chips&ElminsterChips.Robe)!=0?1:0)+((chips&ElminsterChips.Staff)!=0?1:0)+((chips&ElminsterChips.Sword)!=0?1:0);

    private static string SetLabel(int count)=>$"伊尔明斯特之（{count}/5）";
    public static string Label(int count)=>StartPurple+SetLabel(count)+EndColor;

    public static string SetText(int count)=>SetLabel(count)+
        "\n（3）套装："+ThreeRules+"\n（4）套装："+FourRules+"\n（5）套装："+FiveRules+"\n生成的牌仅在本局有效。";

    public static string Description(string rules,int count)=>rules+"\n"+StartPurple+SetText(count)+EndColor;
}
