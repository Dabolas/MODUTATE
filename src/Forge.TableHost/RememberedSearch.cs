using Planeswalker.ForgeAot;

public sealed partial class HeadlessMatch
{
    KnownMenu? rememberedSearch;

    // An ordinary own-library search that remembers two picks without shuffling.
    // Continue only along the immediate ChangeZone child. No name-based exception.
    KnownMenu? IssueKnownMenu(int seat,JValue[] a,(string Label,JValue Value)[] selected,bool hand)
    {
        var sa=a[2];
        if(sa.Reference==null || !selected.All(x=>x.Label.StartsWith("look:card:",StringComparison.Ordinal))
            || BotApi(sa)!="ChangeZone" || BotParameter(sa,"Origin")!="Library" ||
            BotParameter(sa,"Destination")!=(hand?"Hand":"Library") || BotParameter(sa,"Shuffle")!="False" ||
            BotParameter(sa,"Mandatory")!="True" ||
            (!hand && (BotParameter(sa,"RememberChanged")!="True" || BotParameter(sa,"ChangeNum")!="2")))
            return null;
        var next=C(sa,"getSubAbility","()Lforge/game/spellability/AbilitySub;").Reference;
        var root=C(sa,"getRootAbility","()Lforge/game/spellability/SpellAbility;").Reference;
        var source=C(sa,"getHostCard","()Lforge/game/card/Card;").Reference;
        if(next==null || root==null || source==null || (!hand && !ReferenceEquals(root,sa.Reference)))
            return null;
        return new KnownMenu(this,seat,training!.Revision,TrainingTurn(),root,source,next,
            selected.Select(r=>((object)r.Value.Reference!,r.Label)).ToArray());
    }

    string[] ResumeKnownMenu(int seat,JValue[] a,JValue[] offered,KnownMenu previous)
    {
        var sa=a[2];
        // This is deliberately narrower than a look permission. NoLook, Random,
        // an opponent target or an unrelated effect must never reach this path.
        if(sa.Reference==null || a[6].Int!=0 || Seat(a[7])!=seat ||
           BotApi(sa)!="ChangeZone" || BotParameter(sa,"NoLooking")!="True" ||
           BotParameter(sa,"Mandatory")!="True" || BotParameter(sa,"Origin")!="Library" ||
           BotParameter(sa,"ChangeType")!="Card.IsRemembered" ||
           BotParameter(sa,"Destination")!=(offered.Length==2?"Hand":"Graveyard") ||
           offered.Any(v=>v.Reference==null || !Zone(seat,"Library").Any(
               c=>ReferenceEquals(c.Reference,v.Reference))))
            throw new HostDecisionGap("unverified remembered search scope");
        var root=C(sa,"getRootAbility","()Lforge/game/spellability/SpellAbility;").Reference;
        var source=C(sa,"getHostCard","()Lforge/game/card/Card;").Reference;
        if(root==null || source==null)throw new HostDecisionGap("missing remembered search root");
        return previous.Reorder(this,seat,training!.Revision,TrainingTurn(),root,source,sa.Reference,
            offered.Select(v=>(object)v.Reference!).ToArray())
            ?? throw new HostDecisionGap("unverified remembered search identity");
    }
}
