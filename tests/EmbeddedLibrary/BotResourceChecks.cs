using Planeswalker.Core;
using Planeswalker.ForgeAot;
using Planeswalker.ForgeConsole;
using Planeswalker.TableHost;

internal static class BotResourceChecks
{
    const string Player="Lforge/game/player/Player;", Card="Lforge/game/card/Card;", Ability="Lforge/game/spellability/SpellAbility;";
    const string State="Lforge/card/CardStateName;";

    public static int Run(CardDatabase db,byte[] types,byte[] text,bool observe)
    {
        if(!observe){
            CheckRequiredAttackers();
            RunMatch(CheckOpponentTargets,_=>{});
        }
        Protection("Divination",0);
        Protection("Murder",1);
        Prepared(5,staleTrait:true);
        if(!observe){
            Prepared(6,staleTrait:false);
            Prepared(1,staleTrait:true);
            SacrificeOutlet(lethal:false);
            SacrificeOutlet(lethal:true);
            LifeActivation(TableBotStyle.Replay, raid:false);
            LifeActivation(TableBotStyle.Balanced, raid:true);
            LifeActivationBudget(20, expectPayment:true);
            LifeActivationBudget(9, expectPayment:false);
        }
        return 0;

        void ProtectCheck(bool ok,string message){if(!ok&&!observe)throw new InvalidOperationException(message);}

        void CheckRequiredAttackers()
        {
            // Untaxed Brigands must attack, but the Pikers may stay home.
            var army=Enumerable.Repeat("Mountain",20).Concat(Enumerable.Repeat("Goblin Brigand",10))
                .Concat(Enumerable.Repeat("Goblin Piker",10)).ToArray();
            var lands=Enumerable.Repeat("Plains",40).ToArray();
            var forcedTurns=new HashSet<int>();
            bool optedOut=false;
            int[] Select(TrainingDecision d)
            {
                if(d.Kind!="DeclareAttackers"||d.Seat!=0)return d.Suggested;
                if(d.Candidates.Any(c=>c.Contains("Goblin Brigand"))){
                    if(d.Min!=1||d.Max!=1||d.Candidates.Length!=1)throw new InvalidOperationException("Expected one required attacker");
                    forcedTurns.Add(d.Turn);
                    return [0];
                }
                if(d.Min!=0)throw new InvalidOperationException("Unexpected required attacker");
                if(forcedTurns.Contains(d.Turn)&&d.Candidates.Any(c=>c.Contains("Goblin Piker")))optedOut=true;
                return [];
            }
            var result=HeadlessMatch.Train(db,types,text,[army,lands],89700L,0,["external","external"],Select);
            if(!result.HasOutcome||!result.Won[0]||!optedOut)throw new InvalidOperationException("Missing optional attack after a required attacker");
            Console.WriteLine("Required attackers: mandatory Brigand and optional Piker passed.");
        }

        // Use the actual parsed spell or ability, not a string match on ValidTgts.
        void CheckOpponentTargets(L3Game g)
        {
            foreach(var (name,spell) in new[]{
                ("Corpse Traders",false), ("Down for Repairs",true), ("Dread Rider",false),
                ("Pilfering Imp",false), ("Rag Man",false), ("The Torment of Gollum",true)
            }){
                for(int seat=0;seat<2;seat++){
                    var card=g.Card(name,seat,spell?"Hand":"Battlefield");
                    var ability=g.Rt.ListItems(g.Call(card,"getSpellAbilities","()Lforge/util/collect/FCollectionView;"))
                        .Single(a=>g.Call(a,"usesTargeting","()Z").Int!=0);
                    g.Call(ability,"setActivatingPlayer","("+Player+")V",g.Players[seat]);
                    bool Legal(int target)=>g.Call(ability,"canTarget","(Lforge/game/GameObject;)Z",g.Players[target]).Int!=0;
                    if(Legal(seat)||!Legal(1-seat))throw new InvalidOperationException($"{name} seat {seat} should only target an opponent");
                    Console.WriteLine($"Opponent targeting: {name} seat {seat} passed.");
                }
            }
        }

        void Protection(string spell,int expected)
        {
            RunMatch(g=>{
                g.Card(spell,0,"Hand");
                g.Card("Island",0,"Battlefield");
                g.Card("Swamp",0,"Battlefield");
                g.Card("Swamp",0,"Battlefield");
                foreach(string land in new[]{"Forest","Forest","Forest","Forest"})g.Card(land,1,"Battlefield");
                g.Card("Sylvan Safekeeper",1,"Battlefield");
                g.Card("Grizzly Bears",1,"Battlefield");
                g.Card("Hill Giant",1,"Battlefield");
            },driver=>{
                var (initial,send)=driver;
                int landCount(MatchView v)=>v.players[1].cards.Count(c=>c.zone=="Battlefield"&&c.land);
                int before=landCount(initial);
                var view=send(initial,"card",[initial.players[0].cards.Single(c=>c.zone=="Hand"&&c.name==spell).id]);
                if(view.choice is {} targets){
                    int bear=targets.options.Single(t=>t.target?.name=="Grizzly Bears").id;
                    view=send(view,"choice",[bear]);
                }
                var shieldTargets=new List<string>();
                var recorded=new HashSet<int>();
                for(int i=0;view.stackItems.Length>0&&i<18;i++){
                    foreach(var item in view.stackItems.Where(item=>item.source?.name=="Sylvan Safekeeper"&&recorded.Add(item.id)))
                        shieldTargets.Add(item.targets.Single().name);
                    view=send(view,"ok",[]);
                }
                int paid=before-landCount(view);
                bool bearSurvived=view.players[1].cards.Any(c=>c.name=="Grizzly Bears"&&c.zone=="Battlefield");
                Console.WriteLine($"{spell}: lands sacrificed={paid}, targets={string.Join(",",shieldTargets)}, Bear survived={bearSurvived}");
                ProtectCheck(view.stackItems.Length==0&&paid==expected&&shieldTargets.Count==expected&&bearSurvived&&
                    (expected==0||shieldTargets.Single()=="Grizzly Bears"),"Incorrect sacrifice or protection response to "+spell);
            });
        }

        void Prepared(int mana,bool staleTrait)
        {
            string creature="Emeritus of Ideation", spell="Ancestral Recall";
            RunMatch(g=>{
                var card=g.Card(creature,1,"Hand");
                for(int i=0;i<mana;i++)g.Card("Island",1,"Battlefield");
                // Give the hand card an erroneously exposed spell trait while its
                // visible state is still the creature. Resetting the visible face alone cannot remove this offer.
                if(staleTrait){
                    var front=g.Call(card,"getCurrentState","()Lforge/game/card/CardState;");
                    var other=g.Call(card,"getState","("+State+")Lforge/game/card/CardState;",g.Enum("forge/card/CardStateName","PreparedSpell"));
                    var alternate=g.Rt.ListItems(g.Call(other,"getSpellAbilities","()Lforge/util/collect/FCollectionView;")).Single(a=>g.Call(a,"isSpell","()Z").Int!=0);
                    g.Call(front,"addSpellAbility","("+Ability+")Z",alternate);
                    if(!observe){
                        var controller=g.Call(g.Players[1],"getController","()Lforge/game/player/PlayerController;");
                        var choose=g.Decision("getAbilityToPlay");
                        if(choose(controller,[card,g.Rt.ListOf([alternate]),default]).Value.Reference!=null)
                            throw new InvalidOperationException("An effect offered the prepared face from hand");
                        var frontSpell=g.Call(card,"getFirstSpellAbility","()"+Ability);
                        var freeFront=g.Call(frontSpell,"copy","("+Player+")"+Ability,g.Players[1]);
                        g.Call(freeFront,"setCastFromPlayEffect","(Z)V",JValue.I(1));
                        var choice=choose(controller,[card,g.Rt.ListOf([alternate,freeFront]),default]).Value;
                        if(!ReferenceEquals(choice.Reference,freeFront.Reference))
                            throw new InvalidOperationException("A free cast must offer the front face from hand");
                        foreach(string entry in new[]{"playChosenSpellAbility","playSaFromPlayEffect"})
                            if(g.Decision(entry)(controller,[alternate]).Value.Int!=0)
                                throw new InvalidOperationException(entry+" accepted a prepared spell from hand");

                        var unlinked=g.Card(creature,1,"Exile");
                        g.Call(unlinked,"setGamePieceType","(Lforge/card/GamePieceType;)V",g.Enum("forge/card/GamePieceType","TOKEN"));
                        g.Call(unlinked,"setState","("+State+"Z)Z",g.Enum("forge/card/CardStateName","PreparedSpell"),JValue.I(1));
                        var orphanedSpell=g.Call(unlinked,"getFirstSpellAbility","()"+Ability);
                        g.Call(orphanedSpell,"setActivatingPlayer","("+Player+")V",g.Players[1]);
                        foreach(var offeredCard in new[]{card,unlinked})
                            if(choose(controller,[offeredCard,g.Rt.ListOf([orphanedSpell]),default]).Value.Reference!=null)
                                throw new InvalidOperationException("An unlinked token offered a prepared spell");
                        foreach(string entry in new[]{"playChosenSpellAbility","playSaFromPlayEffect"})
                            if(g.Decision(entry)(controller,[orphanedSpell]).Value.Int!=0)
                                throw new InvalidOperationException(entry+" accepted an unlinked exile token");
                    }
                }
                var priority=g.Decision("chooseSpellAbilityToPlay");
                g.SetDecision("chooseSpellAbilityToPlay",(controller,args)=>{
                    if(ReferenceEquals(g.Call(controller,"getPlayer","()"+Player).Reference,g.Players[1].Reference))
                        g.Call(g.Players[1],"setLandsPlayedThisTurn","(I)V",JValue.I(1));
                    return priority(controller,args);
                });
            },driver=>{
                var (view,send)=driver;
                var casts=new List<(CardView Source,int Paid)>();
                var recorded=new HashSet<int>();
                for(int i=0;i<32&&view.turn<3;i++){
                    foreach(var item in view.stackItems.Where(item=>!item.ability&&item.playerId==1&&recorded.Add(item.id)))
                        casts.Add((item.source,view.players[1].cards.Count(c=>c.zone=="Battlefield"&&c.land&&c.tapped)));
                    view=send(view,view.declaringAttackers?"noAttack":"ok",[]);
                }
                Console.WriteLine($"{mana} Islands, stale trait={staleTrait}: {string.Join(", ",casts.Select(c=>$"{c.Source.name} ({c.Paid} lands tapped, prepared={c.Source.preparedCopy})"))}");
                if(mana==1){ProtectCheck(casts.Count==0,"BOT cast the prepared face with only one mana");return;}
                ProtectCheck(casts.Count==(mana==5?1:2)&&casts[0].Source.name==creature&&casts[0].Paid==5&&
                    (mana==5||casts[1].Source.name==spell&&casts[1].Source.preparedCopy&&casts[1].Paid==6),"Wrong order, cost, or source when BOT cast a prepare card");
            });
        }

        void SacrificeOutlet(bool lethal)
        {
            string outlet=lethal?"Goblin Bombardment":"Viscera Seer";
            RunMatch(g=>{
                g.Card("Divination",0,"Hand");
                for(int i=0;i<3;i++)g.Card("Island",0,"Battlefield");
                g.Card(outlet,1,"Battlefield");
                g.Card("Grizzly Bears",1,"Battlefield");
                g.Card("Hill Giant",1,"Battlefield");
                if(lethal)g.Call(g.Players[0],"setLife","(I"+Ability+")Z",JValue.I(1),default);
            },driver=>{
                var (view,send)=driver;
                view=send(view,"card",[view.players[0].cards.Single(c=>c.zone=="Hand"&&c.name=="Divination").id]);
                for(int step=0;step<8&&view.stackItems.Any(item=>item.source?.name=="Divination");step++){
                    if(view.stackItems.Any(item=>item.source?.name==outlet))break;
                    view=send(view,"ok",[]);
                }
                bool activated=view.stackItems.Any(item=>item.source?.name==outlet);
                Console.WriteLine($"{outlet}: activated={activated}, board={string.Join(",",view.players[1].cards.Where(c=>c.zone=="Battlefield").Select(c=>c.name))}");
                if(activated!=lethal||!view.players[1].cards.Any(c=>c.name=="Hill Giant"&&c.zone=="Battlefield")||
                    view.players[1].cards.Any(c=>c.name=="Grizzly Bears"&&c.zone=="Battlefield")==lethal)
                    throw new InvalidOperationException("Wrong resource decision for "+outlet);
            });
        }

        void LifeActivation(TableBotStyle style,bool raid)
        {
            int[] seats=raid?[1,2,3]:[1];
            RunMatch(g=>{
                if(raid)g.Call(g.Zone(1,"SchemeDeck"),"removeAllCards","(Z)V",JValue.I(1));
                foreach(int seat in seats){
                    g.Call(g.Zone(seat,"Battlefield"),"removeAllCards","(Z)V",JValue.I(1));
                    g.Card("Unspeakable Symbol",seat,"Battlefield");
                    g.Card("Wall of Frost",seat,"Battlefield");
                }
            },driver=>{
                var (view,send)=driver;
                var originalLife=view.players.Select(player=>player.life).ToArray();
                int openingTurn=view.turn;
                for(int i=0;i<32&&(view.turn<=openingTurn||view.phase!="MAIN1");i++){
                    if(view.gameOver||view.stackItems.Any(item=>item.source?.name=="Unspeakable Symbol")||
                        !view.players.Select(player=>player.life).SequenceEqual(originalLife))
                        throw new InvalidOperationException("An unsupervised counter activation spent life outside combat");
                    view=send(view,view.declaringAttackers?"noAttack":"ok",[]);
                }
                if(view.gameOver||view.turn<=openingTurn||!view.players.Select(player=>player.life).SequenceEqual(originalLife))
                    throw new InvalidOperationException("Repeated payment lowered the players' life totals");
                Console.WriteLine($"Unspeakable Symbol ({style}, raid={raid}): life stayed {string.Join("/",originalLife)} for the full turn cycle");
            },style,raid);
        }

        void LifeActivationBudget(int startingLife,bool expectPayment)
        {
            var payments=new Dictionary<int,int>();
            RunMatch(g=>{
                g.Call(g.Players[1],"setLife","(I"+Ability+")Z",JValue.I(startingLife),default);
                var greed=g.Card("Greed",1,"Battlefield");
                for(int i=0;i<5;i++)g.Card("Swamp",1,"Battlefield");
                var play=g.Decision("playChosenSpellAbility");
                g.SetDecision("playChosenSpellAbility",(ctrl,args)=>{
                    if(!ReferenceEquals(g.Call(args[0],"getHostCard","()"+Card).Reference,greed.Reference))
                        return play(ctrl,args);
                    int turn=g.Call(g.Phase,"getTurn","()I").Int, before=g.Life(1);
                    var action=play(ctrl,args);
                    if(action.Value.Int!=0){
                        if(g.Life(1)!=before-2)throw new InvalidOperationException("Greed paid the wrong amount of life");
                        payments[turn]=payments.TryGetValue(turn,out int count)?count+1:1;
                    }
                    return action;
                });
            },driver=>{
                var (view,send)=driver;
                int openingTurn=view.turn;
                for(int i=0;i<32&&(view.turn<=openingTurn||view.phase!="MAIN1");i++)
                    view=send(view,view.declaringAttackers?"noAttack":"ok",[]);
                if(view.turn<=openingTurn||(payments.Count>0)!=expectPayment||payments.Values.Any(count=>count>1)||
                    view.players[1].life!=startingLife-2*payments.Values.Sum())
                    throw new InvalidOperationException("The draw activation did not respect the life reserve");
                Console.WriteLine($"Greed: starting life={startingLife}, remaining life={view.players[1].life}, payments by turn={string.Join(",",payments.Select(entry=>$"{entry.Key}={entry.Value}"))}");
            });
        }

        void RunMatch(Action<L3Game> setup,Action<(MatchView View,Func<MatchView,string,int[],MatchView> Send)> exercise,
            TableBotStyle style=TableBotStyle.Balanced,bool raid=false)
        {
            var basics=new DuelDeck(Enumerable.Repeat("Plains",60).ToArray());
            HeadlessMatch Create()
            {
                HeadlessMatch match;
                if(raid){
                    var commander=DuelDeck.FromCommander(Enumerable.Repeat("Island",99).ToArray(),["Ilsensine"]);
                    match=HeadlessMatch.CreateArchenemy(db,types,text,basics,commander,[commander,commander],["盖尔","影心"],6142);
                }else{
                    match=new HeadlessMatch(db,types,text,basics,basics,6142,botStyle:style);
                }
                match.FirstMainFixture=setup;
                return match;
            }
            using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(2));
            using var session=new DuelSession(Create,["MAIN1","END_OF_TURN"]);
            var worker=Task.Run(()=>session.Run(timeout.Token));
            try{
                MatchView Next(long previous){
                    while(!timeout.IsCancellationRequested){
                        var v=session.View;
                        if(v.status=="error")throw new InvalidOperationException(v.error,session.Error);
                        if(v.gameOver||v.inputReady&&v.inputId!=previous)return v;
                        Thread.Sleep(1);
                    }
                    throw new TimeoutException("Missing playable state");
                }
                MatchView Send(MatchView v,string cmd,int[] ids){
                    if(!session.Send(v.inputId,cmd,ids))throw new InvalidOperationException("Rejected "+cmd);
                    return Next(v.inputId);
                }
                var view=Next(-1);
                while(!view.priorityWindow||view.phase!="MAIN1")view=Send(view,"ok",[]);
                exercise((view,Send));
            }finally{session.Dispose();worker.GetAwaiter().GetResult();}
        }
    }
}
