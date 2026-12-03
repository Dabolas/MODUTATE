namespace Planeswalker.TableHost;

[Flags]
public enum UrzaChips { None=0, Head=1, Body=2, Device=4 }

public static class UrzaSet
{
    public const string HeadName="克撒之颅模组", BodyName="克撒之躯模组", DeviceName="克萨之器模组";
    public const string HeadRules="你下一张神器、瞬间或法术咒语的施放费用减少{2}。";
    public const string BodyRules="防止你在每位对手的第一个回合中受到的所有伤害。";
    public const string DeviceRules="开局时，随机将克撒的眼镜、克撒的饰品或克萨的圣杯之一生成在你的手牌中。";
    public const int Blue=0x54B4FF;
    private const string StartBlue="<color=#54B4FF>", EndBlue="</color>";

    public static int Count(UrzaChips chips)=>
        ((chips&UrzaChips.Head)!=0?1:0)+((chips&UrzaChips.Body)!=0?1:0)+((chips&UrzaChips.Device)!=0?1:0);

    private static string SetLabel(int count)=>$"克撒之（{count}/3）";
    public static string Label(int count)=>StartBlue+SetLabel(count)+EndBlue;

    public static string SetText(int count)=>SetLabel(count)+
        "\n（2）套装：开局时将一张克撒传置入战场。\n（3）套装：在手牌生成一张费用为{3}的鹏洛客克撒。\n生成的牌仅在本局有效。";

    public static string Description(string rules,int count)=>rules+"\n"+StartBlue+SetText(count)+EndBlue;
}
