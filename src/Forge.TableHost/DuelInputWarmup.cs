using Planeswalker.ForgeConsole;
using Planeswalker.TableHost;

public sealed partial class HeadlessMatch
{
    static int raidInputPrepared;
    IEnumerator<int>? idleInputPreparation;
    internal IEnumerator<int>? TakeInputPreparation()
    {
        var work=idleInputPreparation;
        idleInputPreparation=null;
        return work;
    }

    // Exercise both the translated rules and the native snapshot/priority paths that
    // the runtime compiles on first use. Only immutable card data is shared with
    // the visible game. No session, replay, rewards or save is attached to this table.
    static IEnumerable<int> PrepareRaidInput(CardDatabase database,byte[] types,ConsoleLocalization localization)
    {
        if(Volatile.Read(ref raidInputPrepared)!=0)yield break;
        var lands=new DuelDeck(Enumerable.Repeat("Island",10).ToArray());
        var sample=new HeadlessMatch(database,types,localization,lands,lands,6142,null,TableBotStyle.Replay,false){PromptSnapshotsOnly=true};
        sample.SetStops(new[]{"MAIN1"});
        bool tapped=false;
        while(!sample.Finished){
            yield return 0;
            if(!sample.Waiting){
                sample.Tick();
                continue;
            }
            var view=sample.View;
            if(view.turn>2)yield break;
            if(tapped&&view.priorityWindow){
                Volatile.Write(ref raidInputPrepared,1);
                yield break;
            }
            var cards=view.players[0].cards;
            var source=cards.FirstOrDefault(c=>c.zone=="Battlefield"&&c.canProduceMana);
            var land=cards.FirstOrDefault(c=>c.zone=="Hand"&&c.canPlayLand);
            bool accepted;
            if(source!=null){
                accepted=sample.Submit(view.inputId,"cardUseLand",source.id);
                tapped=accepted;
            }else if(land!=null){
                accepted=sample.Submit(view.inputId,"cardLand",land.id);
            }else{
                // Two basic-land decks have only Keep and Pass prompts on this path.
                if(view.choice!=null)yield break;
                accepted=sample.Submit(view.inputId,"ok");
            }
            if(!accepted)yield break;
        }
    }
}
