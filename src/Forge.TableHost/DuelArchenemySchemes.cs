using Planeswalker.Core;
using Planeswalker.ForgeAot;

public sealed partial class HeadlessMatch
{
    internal const int RaidSchemeCount=45;
    private static readonly string[] IlsensineSchemes =
    {
        "A Display of My Dark Power", "A Premonition of Your Demise",
        "A Reckoning Approaches", "All Shall Smolder in My Wake",
        "All in Good Time", "Approach My Molten Realm",
        "Behold My Grandeur", "Behold the Power of Destruction",
        "Bow to My Command", "Dance, Pathetic Marionette",
        "Dark Wings Bring Your Downfall", "Drench the Soil in Their Blood",
        "Every Dream a Nightmare", "Evil Comes to Fruition",
        "Fear My Authority", "I Am Never Alone",
        "I Am Untouchable", "I Call for Slaughter",
        "I Delight in Your Convulsions", "I Know All, I See All",
        "I Bask in Your Silent Awe", "Imprison This Insolent Wretch",
        "Introductions Are in Order", "Into the Earthen Maw",
        "Kneel Before My Legions", "Know Naught but Fire",
        "Look Skyward and Despair", "Mine Is the Only Truth",
        "Mortal Flesh Is Weak", "My Champion Stands Supreme",
        "My Crushing Masterstroke", "My Forces Are Innumerable",
        "My Followers Ascend", "My Tendrils Run Deep",
        "My Wealth Will Bury You", "My Wings Enfold All",
        "No One Will Hear Your Cries", "Nothing Can Stop Me Now",
        "Realms Befitting My Majesty", "Roots of All Evil",
        "Rot Like the Scum You Are", "Rotted Ones, Lay Siege",
        "The Iron Guardian Stirs", "The Mighty Will Fall",
        "The Pieces Are Coming Together", "The Very Soil Shall Shake",
        "This World Belongs to Me", "Time Bends to My Will",
        "Tooth, Claw, and Tail", "When Will You Learn?",
        "Which of You Burns Brightest?", "You Are Unworthy of Mercy",
        "You Cannot Hide from Me", "You Will Know True Suffering",
        "Your Fate Is Thrice Sealed", "Your Inescapable Doom",
        "Your Nightmares Are Delicious", "Your Own Face Mocks You",
        "Your Puny Minds Cannot Fathom", "Your Will Is Not Your Own",
    };

    private CardView[] schemeRoster=Array.Empty<CardView>();
    private CardView? lastScheme;

    internal static string[] ChooseRaidSchemes(long seed)
    {
        var pool=(string[])IlsensineSchemes.Clone();
        var random=new Random(unchecked((int)(seed^(seed>>32)^0x51C34E)));
        for(int i=0;i<RaidSchemeCount;i++){
            int pick=random.Next(i,pool.Length);
            (pool[i],pool[pick])=(pool[pick],pool[i]);
        }
        return pool.Take(RaidSchemeCount).ToArray();
    }

    private void InstallArchenemySchemes()
    {
        schemeRoster=ChooseRaidSchemes(Seed).Select(name=>Card(g.Card(name,1,"SchemeDeck"),"SchemeRoster"))
            .OrderBy(card=>card.name,StringComparer.Ordinal).ToArray();

        // This notification follows the actual move and any replacement effects.
        // A scheme can finish between UI frames, including during a fast pass.
        const string owner="forge/game/trigger/TriggerHandler",sig="(Lforge/game/trigger/TriggerType;Ljava/util/Map;Z)V";
        var original=g.Rt.Program.Classes[owner].Methods["runTrigger"+sig];
        var setInMotion=g.Enum("forge/game/trigger/TriggerType","SetInMotion");
        var key=g.Enum("forge/game/ability/AbilityKey","Scheme");
        g.Rt.Bind(owner,"runTrigger",sig,(_,receiver,args)=>{
            if(ReferenceEquals(args[0].Reference,setInMotion.Reference)){
                var scheme=C(args[1],"get","(Ljava/lang/Object;)Ljava/lang/Object;",key);
                if(scheme.Reference!=null)lastScheme=Card(scheme,"SchemeHistory");
            }
            return JHostResult.Schedule(new JFrame(original,receiver,args));
        });
    }
}
