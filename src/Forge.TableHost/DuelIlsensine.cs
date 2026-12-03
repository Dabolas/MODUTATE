using Planeswalker.ForgeAot;
using Planeswalker.ForgeConsole;

public sealed partial class HeadlessMatch
{
    readonly bool ilsensineBoss;
    IEnumerable<int> IlsensineOpponents()=>Enumerable.Range(0,g.Players.Count).Where(i=>i!=1&&!B(g.Players[i],"hasLost"));

    bool PsychicDominionPlay(JValue ability)=>ability.Reference!=null&&BotApi(ability)=="Play"&&
        Name(C(ability,"getHostCard","()"+BotCard))==CardDatabase.IlsensineName;

    int StolenSpellValue(JValue card)
    {
        if(card.Reference==null||B(card,"isLand"))return -1;
        string name=Name(card);
        if(name is "Time Walk" or "Expropriate")return 90;
        var spell=C(card,"getFirstSpellAbility","()Lforge/game/spellability/SpellAbility;");
        if(spell.Reference==null)return -1;
        if(BotApi(spell)=="Counter"){
            var asBoss=C(spell,"copy","("+BotPlayer+")Lforge/game/spellability/SpellAbility;",g.Players[1]);
            var entries=Items(g.Stack);
            return entries.Any(entry=>{
                var target=C(entry,"getSpellAbility","()Lforge/game/spellability/SpellAbility;");
                return B(target,"isSpell")&&!FriendlySeat(C(target,"getActivatingPlayer","()"+BotPlayer),1)&&
                    C(asBoss,"canTargetSpellAbility","(Lforge/game/spellability/SpellAbility;)Z",target).Int!=0;
            })?28:-1;
        }
        if(B(card,"isPermanent"))return 24+BotPermanentValue(card);
        if(name=="Ancestral Recall")return 42;
        return 6+Math.Min(10,BotCost(card));
    }

    void InstallIlsensineDecisions()
    {
        var choose=g.Decision("chooseSingleEntityForEffect")!;
        g.SetDecision("chooseSingleEntityForEffect",(ctrl,args)=>{
            if(ControllerSeat(ctrl)!=1||!PsychicDominionPlay(args[2]))return choose(ctrl,args);
            var best=Items(args[0]).Select(card=>(Card:card,Value:StolenSpellValue(card))).OrderByDescending(row=>row.Value).FirstOrDefault();
            return JHostResult.Complete(best.Value<0&&args[4].Int!=0?default:best.Card);
        });
        var confirm=g.Decision("confirmAction")!;
        g.SetDecision("confirmAction",(ctrl,args)=>ControllerSeat(ctrl)==1&&PsychicDominionPlay(args[0])
            ?JHostResult.Complete(JValue.I(StolenSpellValue(args[4])>=0?1:0)):confirm(ctrl,args));
        botPayableX=(sa,seat,legal)=>{
            int maximum=legal[legal.Count-1];
            if(seat!=1||Name(C(sa,"getHostCard","()"+BotCard))!="Drown in Dreams")return maximum;
            var chosen=C(sa,"getSubAbility","()Lforge/game/spellability/AbilitySub;");
            bool drawing=false,milling=false;
            while(chosen.Reference!=null){
                string api=BotApi(chosen);
                drawing|=api=="Draw";milling|=api=="Mill";
                chosen=C(chosen,"getSubAbility","()Lforge/game/spellability/AbilitySub;");
            }
            int limit=drawing?Math.Min(maximum,Math.Max(0,g.Count(1,"Library")-1)):maximum;
            int millFactor=Zone(1,"Battlefield").Any(c=>Name(c)=="Bruvac the Grandiloquent")?4:2;
            int smallest=IlsensineOpponents().Select(i=>g.Count(i,"Library")).DefaultIfEmpty(int.MaxValue).Min();
            var hand=Zone(1,"Hand").Select(Name).ToArray();
            int reserve=hand.Any(n=>n is "An Offer You Can't Refuse" or "Swan Song")?1:hand.Contains("Drown in the Loch")?2:0;
            if(maximum>=3&&!(milling&&(long)maximum*millFactor>=smallest))limit=Math.Min(limit,maximum-reserve);
            for(int i=legal.Count-1;i>=0;i--)if(legal[i]<=limit)return legal[i];
            return legal[0];
        };
        botResourceX=(sa,seat,min,max)=>{
            if(seat!=1||Name(C(sa,"getHostCard","()"+BotCard))!="Toxic Deluge")return null;
            var ours=Zone(1,"Battlefield").Where(c=>B(c,"isCreature"));
            var theirs=IlsensineOpponents().SelectMany(i=>Zone(i,"Battlefield")).Where(c=>B(c,"isCreature"));
            return Math.Max(min,DelugeX(ours,theirs,Math.Min(max,g.Life(1)-1)));
        };
    }

    int DelugeX(IEnumerable<JValue> ours,IEnumerable<JValue> theirs,int ceiling)
    {
        // Evaluate each toughness threshold once. Damage already marked does not reduce toughness.
        var swings=new SortedDictionary<int,int>();
        void Count(JValue card,int sign){
            int x=C(card,"getNetToughness","()I").Int;
            if(x<=0||x>ceiling)return;
            swings.TryGetValue(x,out int prior);
            swings[x]=prior+sign*BotPermanentValue(card);
        }
        foreach(var card in ours)Count(card,-1);
        foreach(var card in theirs)Count(card,1);
        int best=0,bestScore=0,total=0;
        foreach(var swing in swings){
            total+=swing.Value;
            int score=total-2*swing.Key;
            if(score>bestScore){bestScore=score;best=swing.Key;}
        }
        return best;
    }

    IEnumerable<JValue> IlsensineTutorOrder(JValue[] options)
    {
        int threats=IlsensineOpponents().Sum(i=>Zone(i,"Battlefield").Count(c=>B(c,"isCreature")));
        var own=Zone(1,"Battlefield");
        bool behind=threats>=own.Count(c=>B(c,"isCreature"))+2;
        bool bruvac=own.Any(c=>Name(c)=="Bruvac the Grandiloquent");
        return options.OrderByDescending(c=>Name(c) switch{
            "Damnation" when behind=>90,
            "Maddening Cacophony" when bruvac=>85,
            "Ancestral Recall" when g.Count(1,"Hand")<=3=>80,
            "Time Walk"=>75,"Ancestral Recall"=>70,"Cyclonic Rift"=>60,_=>0
        });
    }

    int? IlsensineSpellValue(JValue ability,string name,BotWindow window,BotHandState hand,Lazy<bool> commander,
        Lazy<JValue[]> ours,Lazy<JValue[]> theirs)
    {
        bool endStep=!window.OwnTurn&&window.Phase=="END_OF_TURN";
        switch(name){
            case "Toxic Deluge":return DelugeX(ours.Value,theirs.Value,g.Life(1)-1)>0?48:0;
            case "Mind Flayer":return theirs.Value.Length>0?51:0;
            case "Mox Jet":case "Mox Sapphire":case "Sol Ring":case "Black Lotus":
            case "Arcane Signet":case "Dimir Signet":return hand.Lands<6?65:34;
            case CardDatabase.IlsensineName:return 58;
            case "Bruvac the Grandiloquent":return 53;
            case "Phenax, God of Deception":case "Captain N'ghathrod":return 44;
            case "Maddening Cacophony":case "Fractured Sanity":
                return Zone(1,"Battlefield").Any(c=>Name(c)=="Bruvac the Grandiloquent")?52:27;
            case "Drown in Dreams":
                if(!endStep&&!(window.OwnMain&&hand.SpellCards<=2))return 0;
                return TableManaCapacity(ability,1)>3?39:0;
            case "Ancestral Recall":case "Brainstorm":case "Consider":
                return endStep||window.OwnMain&&(commander.Value||hand.SpellCards<=2)?38:0;
            default:return null;
        }
    }
}
