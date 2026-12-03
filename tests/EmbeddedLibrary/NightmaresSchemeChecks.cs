using Planeswalker.ForgeAot;
using Planeswalker.ForgeConsole;
using Planeswalker.TableHost;

internal static class NightmaresSchemeChecks
{
    internal static int Run(CardDatabase database,byte[] types,byte[] messages)
    {
        const string schemeName="Your Nightmares Are Delicious";
        const string cardType="Lforge/game/card/Card;";
        const string abilityType="Lforge/game/spellability/SpellAbility;";
        var islands=new DuelDeck(Enumerable.Repeat("Island",60).ToArray());
        var guest=DuelDeck.FromCommander(Enumerable.Repeat("Wastes",99).ToArray(),new[]{"Karlach, Fury of Avernus"});
        foreach(var hands in new[]{new[]{3,4,5},new[]{3,6,6},new[]{8,3,5},new[]{5,7,6}}){
            int[] heroes={0,2,3};
            int[] discarded=hands.Select(size=>Math.Max(0,size-5)).ToArray();
            int bossBefore=-1,schemeId=-1,prompts=0;
            int[] beforeGraves=new int[heroes.Length];
            int[] selected=Array.Empty<int>();
            bool sawScheme=false,verified=false;
            L3Game engine=null;
            var match=HeadlessMatch.CreateArchenemy(database,types,messages,islands,guest,new[]{guest,guest},new[]{"盖尔","影心"},6142);
            match.SetStops(new[]{"MAIN1"});
            match.FirstMainFixture=g=>{
                engine=g;
                g.Drain();
                for(int i=0;i<heroes.Length;i++){
                    int seat=heroes[i];
                    var hand=g.Rt.ListItems(g.Call(g.Zone(seat,"Hand"),"getCards","()Lforge/game/card/CardCollectionView;"));
                    foreach(var card in hand.Skip(hands[i]))
                        g.Call(g.Action,"moveToLibrary","("+cardType+"I"+abilityType+")"+cardType,card,JValue.I(-1),default);
                    for(int count=hand.Length;count<hands[i];count++)g.Card("Island",seat,"Hand");
                    beforeGraves[i]=g.Count(seat,"Graveyard");
                }
                g.Card("Island",0,"Battlefield");
                bossBefore=g.Count(1,"Library");
                var scheme=g.Card(schemeName,1,"SchemeDeck");
                schemeId=g.Call(scheme,"getId","()I").Int;
                g.Call(g.Players[1],"setSchemeInMotion","("+abilityType+cardType+")V",default,scheme);
                g.Sba();
            };
            void Reply()
            {
                var view=match.View;
                if(schemeId>=0&&view.stackItems.Any(item=>item.source?.id==schemeId))sawScheme=true;
                if(schemeId>=0&&view.choice is {kind:"discard"} discard){
                    if(discard.min!=discarded[0]||discard.max!=discarded[0]||discarded[0]==0)
                        throw new InvalidOperationException($"{hands[0]} cards in hand produced a discard prompt with bounds {discard.min} to {discard.max}");
                    prompts++;
                    selected=discard.cards.Take(discarded[0]).Select(card=>card.instanceId).ToArray();
                    if(!match.Submit(view.inputId,"choice",discard.options.Take(discarded[0]).Select(option=>option.id).ToArray()))
                        throw new InvalidOperationException("The exact chosen discard was rejected");
                    return;
                }
                if(sawScheme&&view.stackItems.Length==0&&view.priorityWindow){
                    if(view.lastScheme?.id!=schemeId||view.lastScheme.name!=schemeName)
                        throw new InvalidOperationException("The most recently resolved scheme disappeared from the boss zone's history");
                    for(int i=0;i<heroes.Length;i++){
                        int seat=heroes[i];
                        if(view.players[seat].handCount!=hands[i]-discarded[i]||engine.Count(seat,"Graveyard")!=beforeGraves[i]+discarded[i])
                            throw new InvalidOperationException($"Seat {seat} with {hands[i]} cards should discard {discarded[i]}");
                    }
                    if(prompts!=(discarded[0]>0?1:0)||selected.Any(id=>!view.players[0].cards.Any(c=>c.id==id&&c.zone=="Graveyard")))
                        throw new InvalidOperationException("The scheme must discard only the cards the player chose");
                    int draws=discarded.Sum()<3?3:0;
                    if(view.players[1].libraryCount!=bossBefore-draws)
                        throw new InvalidOperationException($"The boss should draw {draws} when the heroes discarded {discarded.Sum()}: library {bossBefore} -> {view.players[1].libraryCount}");
                    Console.WriteLine($"Hands {string.Join(", ",hands)}: discarded {string.Join(", ",discarded)}, boss drew {draws}, priority returned");
                    verified=true;
                    return;
                }
                var choice=view.choice;
                if(choice!=null&&match.Submit(view.inputId,"choice",choice.options.Take(choice.min).Select(o=>o.id).ToArray()))return;
                if(!match.Submit(view.inputId,view.declaringAttackers?"noAttack":"ok"))
                    throw new InvalidOperationException("Unexpected prompt: "+view.prompt);
            }
            match.WaitForInlineInput=Reply;
            var clock=System.Diagnostics.Stopwatch.StartNew();
            while(!verified&&!match.Finished&&clock.Elapsed<TimeSpan.FromSeconds(45)){
                if(match.Waiting)Reply();
                else match.Tick();
            }
            if(!verified)throw new InvalidOperationException("The scheme did not finish in the four-seat fixture");
        }
        return 0;
    }
}
