using Planeswalker.ForgeAot;

public sealed partial class HeadlessMatch
{
    // Unmoored Ego: the target belongs to the *graveyard* subability.
    // The next two subabilities search that same opponent's hand and library.
    // A DelayedReveal alone is not permission to inspect a private zone.
    bool TrainingNamedSearch(int seat,JValue ability,JValue item,JValue[] domain,JValue[] args)
    {
        if(g.Players.Count!=2 || (uint)seat>1 || args.Length!=9 || Seat(args[8])!=seat ||
           args[0].Reference==null || g.Rt.InspectEnumName(args[0])!="Exile" ||
           args[1].Reference==null || args[4].Int!=0 || args[5].Int is <1 or >4 ||
           args[6].Reference?.ClassName!="forge/game/player/DelayedReveal")return false;
        int other=1-seat;
        var root=C(ability,"getRootAbility","()Lforge/game/spellability/SpellAbility;");
        if(BotApi(root)!="NameCard" || BotParameter(root,"Defined")!="You" ||
           Seat(C(root,"getActivatingPlayer","()Lforge/game/player/Player;"))!=seat)return false;
        var source=C(root,"getHostCard","()"+BotCard);
        if(source.Reference==null)return false;
        JValue Child(JValue sa)=>C(sa,"getSubAbility","()Lforge/game/spellability/AbilitySub;");
        bool Stage(JValue sa,string zone)=>sa.Reference!=null && BotApi(sa)=="ChangeZone" &&
            ReferenceEquals(source.Reference,C(sa,"getHostCard","()"+BotCard).Reference) &&
            BotParameter(sa,"Origin")==zone && BotParameter(sa,"Destination")=="Exile" &&
            BotParameter(sa,"ChangeType")=="Card.NamedCard" && BotParameter(sa,"Chooser")=="You";
        var yard=Child(root);
        if(!Stage(yard,"Graveyard") || BotParameter(yard,"ValidTgts")!="Player.Opponent" ||
           BotParameter(yard,"ChangeNum")!="4")return false;
        var targets=Items(S("forge/game/ability/SpellAbilityEffect","getTargetPlayers",
            "("+SpellObject+")Lforge/game/player/PlayerCollection;",yard));
        if(targets.Length!=1 || Seat(targets[0])!=other)return false;
        var hand=Child(yard);
        if(!Stage(hand,"Hand") || BotParameter(hand,"DefinedPlayer")!="Targeted")return false;
        string origin=BotParameter(ability,"Origin");
        if(origin is not ("Hand" or "Library") ||
           !ReferenceEquals((origin=="Hand"?hand:Child(hand)).Reference,ability.Reference) ||
           !Stage(ability,origin) || BotParameter(ability,"DefinedPlayer")!="Targeted" ||
           BotParameter(ability,"ChangeNum")!="Y")return false;
        foreach(var flag in new[]{"NoLook","NoLooking","Random","RandomChange","ValidTgts"})
            if(C(ability,"hasParam","(Ljava/lang/String;)Z",g.S(flag)).Int!=0)return false;

        var reveal=args[6];
        var owner=C(reveal,"getOwner","()Lforge/game/player/PlayerView;");
        bool MatchesZone(JValue zones)=>Items(zones).Select(z=>g.Rt.InspectEnumName(z)).SequenceEqual(new[]{origin});
        if(owner.Reference==null ||
           !ReferenceEquals(owner.Reference,C(g.Players[other],"getView","()Lforge/game/player/PlayerView;").Reference) ||
           !MatchesZone(args[1]) || !MatchesZone(C(reveal,"getZone","()Ljava/util/Set;")))return false;
        return TrainingNamedDomain(Items(C(source,"getNamedCards","()Ljava/util/List;")).Select(OptionalText).ToArray(),
            Zone(other,origin),Items(C(reveal,"getCards","()Lforge/trackable/TrackableCollection;")),domain,item,
            v=>C(v,"getView","()Lforge/game/card/CardView;"),Name);
    }

    static bool TrainingNamedDomain(string[] names,JValue[] zone,JValue[] views,JValue[] domain,
        JValue item,Func<JValue,JValue> view,Func<JValue,string> name)
    {
        if(names.Length!=1 || string.IsNullOrWhiteSpace(names[0]) || item.Reference==null ||
           zone.Length!=views.Length || domain.Count(v=>ReferenceEquals(v.Reference,item.Reference))!=1)return false;
        var revealed=views.Select(v=>v.Reference).ToHashSet();
        if(revealed.Contains(null) || revealed.Count!=views.Length ||
           !zone.All(v=>revealed.Remove(view(v).Reference)))return false;
        // Only name-checked physical offers leave the host, sorted by public
        // label by the caller. The reveal never populates persistent knowledge.
        return domain.Select(v=>v.Reference).Distinct().Count()==domain.Length &&
            domain.All(v=>v.Reference!=null && zone.Any(z=>ReferenceEquals(z.Reference,v.Reference)) &&
                name(v)==names[0]);
    }
}
