using Planeswalker.ForgeAot;

public sealed partial class HeadlessMatch
{
    // Same reveal convention and boolean ordering as DuelExtraDecisions.
    // Hidden piles expose only their size. Never invoke the name reader for them.
    static string[] TrainingPileLabels(string conceal,JValue[] a,JValue[] b,Func<JValue,string> read)
    {
        if(conceal is not ("True" or "False" or "One"))throw new HostDecisionGap("unknown pile visibility");
        string Pile(int n,JValue[] cards,bool visible)=>"pile:"+n+":"+cards.Length+":"+
            (visible?string.Join(" / ",cards.Select(read).OrderBy(s=>s,StringComparer.Ordinal)):"hidden");
        return [Pile(1,a,conceal=="False"),Pile(2,b,conceal!="True")];
    }
    bool TrainingLookAtTarget(int seat,JValue ability,JValue item,bool dig,JValue[] domain,JValue[] args)
    {
        if(BotParameter(ability,"NoLooking")!="" || BotParameter(ability,"NoLook")!="")return false;
        int other=1-seat;
        var root=C(ability,"getRootAbility","()Lforge/game/spellability/SpellAbility;");
        if(Seat(C(root,"getActivatingPlayer","()Lforge/game/player/Player;"))!=seat)return false;
        bool Targeted(JValue sa)=>Items(S("forge/game/ability/SpellAbilityEffect","getTargetPlayers",
            "("+SpellObject+")Lforge/game/player/PlayerCollection;",sa)).Any(x=>Seat(x)==other);
        if(dig){
            // Exactly the DigEffect.resolve contract (pc 442 and 2051). A
            // trigger can grant one temporary choice from another library.
            // Resolve Defined through Forge and check the actual menu owner.
            if(BotApi(ability)=="Dig" && BotParameter(ability,"Defined")=="TriggeredTarget" &&
               BotParameter(ability,"DigNum")=="3"){
                if(g.Players.Count!=2 || args.Length!=8 || args[1].Int!=1 || args[2].Int!=1 ||
                   Seat(args[6])!=other)return false;
                var resolved=Items(S("forge/game/ability/SpellAbilityEffect","getDefinedPlayersOrTargeted",
                    "("+SpellObject+")Lforge/game/player/PlayerCollection;",ability));
                if(resolved.Length!=1 || Seat(resolved[0])!=other)return false;
                return TrainingTriggeredTopThree(key=>BotParameter(ability,key),
                    key=>C(ability,"hasParam","(Ljava/lang/String;)Z",g.S(key)).Int!=0,
                    Zone(other,"Library").Take(3).ToArray(),domain,item);
            }
            // The one-card targeted Dig menu grants this controller a temporary
            // look only at the actual top card, never the remainder of the zone.
            return BotApi(ability)=="Dig" && BotParameter(ability,"DigNum")=="1" &&
                BotParameter(ability,"ValidTgts")=="Player" && Targeted(ability) &&
                ReferenceEquals(Zone(other,"Library").FirstOrDefault().Reference,item.Reference);
        }
        // Directly targeting an opponent for a single hand-to-exile
        // choice grants this menu a delayed reveal. Verify the complete hand
        // and filtered domain by physical identity, never by translated names.
        if(args.Length==8 && args[4].Reference?.ClassName=="forge/game/player/DelayedReveal" &&
           ReferenceEquals(root.Reference,ability.Reference) && BotApi(ability)=="ChangeZone" &&
           BotParameter(ability,"Origin")=="Hand" && BotParameter(ability,"Destination")=="Exile"){
            var reveal=args[4];
            var targets=Items(S("forge/game/ability/SpellAbilityEffect","getTargetPlayers",
                "("+SpellObject+")Lforge/game/player/PlayerCollection;",root));
            var owner=C(reveal,"getOwner","()Lforge/game/player/PlayerView;");
            if(g.Players.Count!=2 || targets.Length!=1 || Seat(targets[0])!=other ||
               owner.Reference==null || args[0].Reference==null || args[1].Reference==null ||
               Seat(args[7])!=seat || (args[6].Int!=0 && BotParameter(ability,"Optional")!="True") ||
               g.Rt.InspectEnumName(args[0])!="Exile" ||
               !Items(args[1]).Select(v=>g.Rt.InspectEnumName(v)).SequenceEqual(new[]{"Hand"}) ||
               !Items(C(reveal,"getZone","()Ljava/util/Set;")).Select(v=>g.Rt.InspectEnumName(v)).SequenceEqual(new[]{"Hand"}) ||
               !ReferenceEquals(owner.Reference,C(g.Players[other],"getView","()Lforge/game/player/PlayerView;").Reference))
                return false;
            return TrainingHandExile(k=>BotParameter(ability,k),
                k=>C(ability,"hasParam","(Ljava/lang/String;)Z",g.S(k)).Int!=0,
                Zone(other,"Hand"),Items(C(reveal,"getCards","()Lforge/trackable/TrackableCollection;")),
                domain,item,v=>C(v,"getView","()Lforge/game/card/CardView;"),v=>B(v,"isLand"));
        }
        // RepeatEach temporarily remembers the player whose complete hand was
        // just revealed. The card must also be one of this source's imprints.
        if(args.Length==8 && Seat(args[7])==seat && BotApi(ability)=="ChangeZone" &&
           BotParameter(ability,"DefinedPlayer")=="Remembered" &&
           BotParameter(ability,"AlreadyRevealed")=="True" &&
           BotParameter(ability,"Origin")=="Hand" && BotParameter(ability,"Destination")=="Exile" &&
           BotParameter(ability,"Duration")=="UntilHostLeavesPlay" &&
           BotParameter(ability,"Chooser")=="You" && BotParameter(ability,"ChangeNum")=="1" &&
           BotParameter(ability,"ChangeType")=="Creature.IsImprinted"){
            var source=C(ability,"getHostCard","()"+BotCard);
            if(source.Reference==null || g.Players.Count!=2 ||
               C(source,"isRemembered","(Ljava/lang/Object;)Z",g.Players[other]).Int==0 ||
               C(source,"isRemembered","(Ljava/lang/Object;)Z",g.Players[seat]).Int!=0)return false;
            return TrainingVisibleImprints(seat,Zone(other,"Hand"),
                Items(C(source,"getImprintedCards","()Lforge/game/card/CardCollectionView;")),
                domain,item,trainingKnowledge.Read(seat,Zone),Name,v=>B(v,"isCreature"));
        }
        // A ChangeZone child can pick from the specifically revealed opponent
        // hand. Do not infer permission from the mere presence of hidden cards.
        return BotApi(ability)=="ChangeZone" && BotParameter(ability,"Chooser")=="You" &&
            BotParameter(ability,"DefinedPlayer")=="Targeted" &&
            BotParameter(ability,"Origin").Split(',').Contains("Hand") &&
            BotApi(root)=="RevealHand" && Targeted(root) &&
            ReferenceEquals(C(root,"getSubAbility","()Lforge/game/spellability/AbilitySub;").Reference,ability.Reference) &&
            Zone(other,"Hand").Any(x=>ReferenceEquals(x.Reference,item.Reference));
    }

    static bool TrainingHandExile(Func<string,string> param,Func<string,bool> has,
        JValue[] hand,JValue[] views,JValue[] domain,JValue item,Func<JValue,JValue> view,Func<JValue,bool> land)
    {
        bool mandatory=param("Mandatory")=="True" && !has("Optional");
        bool optional=param("Optional")=="True" && !has("Mandatory");
        if(param("ValidTgts")!="Opponent" || param("Chooser")!="You" || param("DefinedPlayer")!="Targeted" ||
           param("ChangeNum")!="1" || param("ChangeType")!="Card.nonLand" || !(mandatory || optional) ||
           has("NoLook") || has("NoLooking") || has("Random") || has("RandomChange"))return false;
        bool Same(JValue[] expected,JValue[] offered)=>expected.Length==offered.Length &&
            expected.Select(v=>v.Reference).Distinct().Count()==expected.Length &&
            offered.All(v=>v.Reference!=null) && offered.Select(v=>v.Reference).Distinct().Count()==offered.Length &&
            expected.All(v=>offered.Any(o=>ReferenceEquals(v.Reference,o.Reference)));
        return item.Reference!=null && domain.Any(v=>ReferenceEquals(v.Reference,item.Reference)) &&
            Same(hand.Select(view).ToArray(),views) && Same(hand.Where(v=>!land(v)).ToArray(),domain);
    }

    static bool TrainingOptionalReveal(int seat,int active,int[] payers,string api,Func<string,string> param,
        string[] zones,string restriction,int count)=>
        (uint)seat<=1 && active==seat && payers.Length==1 && payers[0]==seat &&
        api=="ImmediateTrigger" && param("UnlessPayer")=="You" && param("UnlessSwitched")=="True" &&
        param("UnlessCost")=="Reveal<1/Giant>" && restriction=="Giant" && count==1 &&
        zones.Length==1 && zones[0]=="Hand";

    static bool TrainingTriggeredTopThree(Func<string,string> param,Func<string,bool> has,
        JValue[] top,JValue[] domain,JValue item)
    {
        if(param("WithMayLook")!="True" || param("ExileFaceDown")!="True" ||
           param("DestinationZone")!="Exile" || param("DestinationZone2")!="Graveyard" ||
           param("ChangeValid")!="Card" || param("SkipReorder")!="True" ||
           param("RememberChanged")!="True" || has("NoLook") || has("NoLooking") ||
           has("Random") || has("RandomChange") || has("SourceZone") || has("Chooser") ||
           has("ValidTgts") || has("ChangeNum"))return false;
        // Equal names do not grant access to a different physical copy.
        // The existing dispatch also rejects nulls and duplicate entities.
        return top.Length is >=1 and <=3 && domain.Length==top.Length &&
            top.All(x=>x.Reference!=null && domain.Count(v=>ReferenceEquals(v.Reference,x.Reference))==1) &&
            top.Any(x=>ReferenceEquals(x.Reference,item.Reference));
    }

    static bool TrainingVisibleImprints(int seat,JValue[] hand,JValue[] imprints,JValue[] domain,
        JValue item,string[] revealed,Func<JValue,string> name,Func<JValue,bool> creature)
    {
        if((uint)seat>1 || item.Reference==null || domain.Length==0 || hand.Length==0)return false;
        string prefix=(1-seat)+":Hand:";
        var seen=revealed.Where(label=>label.StartsWith(prefix,StringComparison.Ordinal))
            .OrderBy(s=>s,StringComparer.Ordinal);
        // Fail closed on a partial or expired reveal. No new facts are written.
        if(!seen.SequenceEqual(hand.Select(card=>prefix+name(card)).OrderBy(s=>s,StringComparer.Ordinal)))return false;
        return domain.Count(v=>ReferenceEquals(item.Reference,v.Reference))==1 &&
            domain.Select(v=>v.Reference).Distinct().Count()==domain.Length &&
            domain.All(v=>v.Reference!=null &&
                hand.Any(card=>ReferenceEquals(card.Reference,v.Reference)) &&
                imprints.Any(card=>ReferenceEquals(card.Reference,v.Reference)) && creature(v));
    }

    static bool TrainingClericDraw(int seat,int active,int[] payers,string api,Func<string,string> param)=>
        (uint)seat<=1 && active==seat && payers.Length==1 && payers[0]==seat &&
        api=="LoseLife" && param("UnlessPayer")=="You" && param("Defined")=="You" &&
        param("UnlessCost")=="Draw<1/You>" && param("UnlessSwitched")=="True" &&
        param("LifeAmount")=="1" && param("ConditionPresent")=="Creature.Cleric" &&
        param("ConditionDefined")=="TriggeredCardLKICopy" && param("ConditionCompare")=="EQ1";

    JValue TrainingName(int seat,JValue[] a)
    {
        JValue Choose(string[] labels)=>g.S(labels[TrainingAsk(seat,"chooseCardName","ChooseName",labels,1,1,[0])[0]]);
        if(a.Length==3)return Choose(Items(a[1]).Select(Name).Distinct(StringComparer.Ordinal).ToArray());
        if(a.Length!=4)throw new HostDecisionGap("invalid name predicate");
        // Visible names first. Browse the public catalogue in predicate-checked
        // pages without exposing a single unseen name from a player's deck.
        var visible=ProjectFor(seat,trainingKnowledge);
        var names=visible.players.SelectMany(p=>p.battlefield.Select(c=>c.name).Concat(p.graveyard)
            .Concat(p.exile).Concat(p.hand)).Concat(visible.stack).Where(catalogue.ContainsCard).Distinct().ToArray();
        var browse=catalogue.CardNames.OrderBy(n=>n,StringComparer.Ordinal).Except(names).GetEnumerator();
        var legal=new List<string>();
        bool Accept(string candidate)=>FindFace(a,false,candidate).Reference!=null;
        legal.AddRange(names.Where(Accept));
        for(;;){
            while(legal.Count==0 && browse.MoveNext())if(Accept(browse.Current))legal.Add(browse.Current);
            if(legal.Count==0)throw new HostDecisionGap("empty filtered name menu");
            var more=new List<string>();
            while(more.Count<8 && browse.MoveNext())if(Accept(browse.Current))more.Add(browse.Current);
            if(more.Count==0)return Choose(legal.ToArray());
            int k=TrainingAsk(seat,"chooseCardName","ChooseName",legal.Append("browse:more").ToArray(),1,1,[0])[0];
            if(k<legal.Count)return g.S(legal[k]);
            legal=more;
        }
    }
}
