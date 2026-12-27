using Planeswalker.ForgeAot;

public sealed partial class HeadlessMatch
{
    bool TrainingLookAtTarget(int seat,JValue ability,JValue item,bool dig)
    {
        if(BotParameter(ability,"NoLooking")!="" || BotParameter(ability,"NoLook")!="")return false;
        int other=1-seat;
        var root=C(ability,"getRootAbility","()Lforge/game/spellability/SpellAbility;");
        if(Seat(C(root,"getActivatingPlayer","()Lforge/game/player/Player;"))!=seat)return false;
        bool Targeted(JValue sa)=>Items(S("forge/game/ability/SpellAbilityEffect","getTargetPlayers",
            "("+SpellObject+")Lforge/game/player/PlayerCollection;",sa)).Any(x=>Seat(x)==other);
        if(dig){
            // The one-card targeted Dig menu grants this controller a temporary
            // look only at the actual top card, never the remainder of the zone.
            return BotApi(ability)=="Dig" && BotParameter(ability,"DigNum")=="1" &&
                BotParameter(ability,"ValidTgts")=="Player" && Targeted(ability) &&
                ReferenceEquals(Zone(other,"Library").FirstOrDefault().Reference,item.Reference);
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
