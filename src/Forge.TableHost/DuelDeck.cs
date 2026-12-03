namespace Planeswalker.TableHost;

// The declared companion counts as a sideboard card in Constructed play.
public sealed class DuelDeck
{
    public DuelDeck(string[] main,string[]? sideboard=null,string? companion=null)
        : this(main,sideboard,companion,false)
    {
    }

    private DuelDeck(string[] main,string[]? sideboard,string? companion,bool isDraft,string[]? commanders=null)
    {
        Main=main.ToArray();
        Sideboard=sideboard?.ToArray()??Array.Empty<string>();
        Companion=string.IsNullOrWhiteSpace(companion)?null:companion;
        IsDraft=isDraft;
        Commanders=commanders?.ToArray()??Array.Empty<string>();
    }

    // Forge offers the eligible cards in this sideboard before either opening hand is drawn.
    public static DuelDeck FromDraft(string[] main,string[] companionCandidates)=>new(main,companionCandidates,null,true);

    public static DuelDeck FromCommander(string[] main,string[] commanders,string? companion=null)
        =>new(main,null,companion,false,commanders);

    public string[] Main {get;}
    public string[] Sideboard {get;}
    public string? Companion {get;}
    public string[] Commanders {get;}
    public bool TimeLockModule {get;set;}
    public bool CascadeModule {get;set;}
    public bool ContractModule {get;set;}
    public bool AlphaModule {get;set;}
    public bool BlackDiamondModule {get;set;}
    public bool DirectorModule {get;set;}
    public bool LichModule {get;set;}
    public bool RaiseStakeModule {get;set;}
    public bool ReduceStakeModule {get;set;}
    public bool QuozModule {get;set;}
    public bool ArenaModule {get;set;}
    public bool EchoModule {get;set;}
    public bool EnergyModule {get;set;}
    public bool RecruitModule {get;set;}
    public bool FearModule {get;set;}
    public bool MindLordModule {get;set;}

    public DuelDeck WithBossModules()
    {
        var deck=(DuelDeck)MemberwiseClone();
        deck.FearModule=deck.MindLordModule=true;
        return deck;
    }
    public UrzaChips UrzaModules {get;set;}
    public ElminsterChips ElminsterModules {get;set;}
    public bool AnteGame {get;set;}
    public string? InitialAnte {get;set;}
    internal bool IsDraft {get;}
    internal string[] OutsideCards()=>Companion is { } name?Sideboard.Append(name).ToArray():Sideboard;
}
