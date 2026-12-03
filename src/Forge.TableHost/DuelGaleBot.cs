using Planeswalker.ForgeAot;

public sealed partial class HeadlessMatch
{
    const string GaleCommander = "Gale, Waterdeep Prodigy";

    bool GaleConsiderAction(JValue ability, string api, BotWindow window, int seat)
    {
        // Save mana for interaction while the stack is active. Quote routine
        // card selection in our main phase or before our next untap.
        if (api is "Draw" or "Dig" or "DigUntil" or "Scry" or "Surveil")
            return window.StackEmpty && (window.OwnMain || !window.OwnTurn && window.Phase == "END_OF_TURN");
        if (api == "CopySpellAbility")
            return !window.StackEmpty;
        if (api == "Mana" && BotParameter(ability, "AILogic") == "ManaRitual")
            return window.StackEmpty && window.OwnMain;
        return true;
    }

    int? GalePriorityScore(JValue ability, JValue card, string name, string api, BotWindow window, int seat)
    {
        if (!(window.OwnMain && window.StackEmpty) && api is not ("DamageAll" or "Charm"))
            return null;
        if (!B(ability, "isSpell"))
            return null;

        if (name == "Delayed Blast Fireball")
            return GaleFireballScore(card, seat);
        if (name == "Flame of Anor" && (window.OwnMain || window.CombatTrick || window.Phase == "END_OF_TURN"))
            return 31;
        if (!window.OwnMain || !window.StackEmpty)
            return null;

        // Put cost reducers and spell payoffs in play before spending cantrips.
        return name switch
        {
            GaleCommander => 46,
            "Baral, Chief of Compliance" or "Goblin Electromancer" or "Stormcatch Mentor" => 44,
            "Birgi, God of Storytelling" or "Storm-Kiln Artist" or "Mindsplice Apparatus" => 41,
            "Archmage Emeritus" or "Guttersnipe" or "Electrostatic Field" or "Firebrand Archer" or
                "Kessig Flamebreather" or "Veyran, Voice of Duality" or "Talrand, Sky Summoner" => 37,
            "Arcane Bombardment" or "Thousand-Year Storm" => 35,
            _ => null
        };
    }

    int GaleFireballScore(JValue card, int seat)
    {
        int enemy = OpposingSeat(seat);
        int damage = g.In(card, "Exile") ? 5 : 2;
        if (g.Life(enemy) <= damage)
            return 125;

        int kills = 0;
        foreach (var target in Zone(enemy, "Battlefield"))
            if (B(target, "isCreature") && !BotKeyword(target, "Indestructible") && BotHealth(target) <= damage)
                kills++;
        return kills == 0 ? 0 : 31 + Math.Min(18, 6 * kills);
    }

    bool IsGaleReplay(JValue ability, int seat) =>
        seat >= 2 && seat < raidAllyPolicies.Length && raidAllyPolicies[seat] == RaidAllyPolicy.Gale &&
        ability.Reference != null && BotParameter(ability, "AILogic") == "ReplaySpell" &&
        Name(C(ability, "getHostCard", "()" + BotCard)) == GaleCommander;

    int? GaleReplayTargetCount(JValue ability, int min, int max)
    {
        if (min != 0 || max == 0)
            return null;
        int seat = Seat(C(ability, "getActivatingPlayer", "()" + BotPlayer));
        if (!IsGaleReplay(ability, seat))
            return null;
        // A hand full of lands still needs spells. Count only the options
        // that compete for the mana spent on replaying from the graveyard.
        return Zone(seat, "Hand").Where(card => !B(card, "isLand")).Take(3).Count() < 3 ? 1 : 0;
    }

    static int GaleReplayPreference(string name) => name switch
    {
        "Lightning Bolt" => 11,
        "Brainstorm" or "Ponder" or "Serum Visions" or "Gitaxian Probe" => 9,
        "Expressive Iteration" or "Faithless Looting" or "Wrenn's Resolve" or "Flame of Anor" => 7,
        _ => 0
    };

    JValue? GaleReplayTarget(JValue ability, JValue[] legal, int seat)
    {
        if (!IsGaleReplay(ability, seat))
            return null;

        var best = legal[0];
        int bestScore = int.MinValue;
        foreach (var card in legal)
        {
            // Prefer cheap, immediately useful effects to spells that need
            // a particular target on the older stack or a large mana budget.
            int score = GaleReplayPreference(Name(card)) - Math.Min(10, BotCost(card));
            if (score <= bestScore)
                continue;
            best = card;
            bestScore = score;
        }
        return best;
    }

    void InstallGaleReplayDecision()
    {
        var previous = g.Decision("confirmAction")!;
        g.SetDecision("confirmAction", (controller, args) =>
        {
            int seat = ControllerSeat(controller);
            if (!IsGaleReplay(args[0], seat))
                return previous(controller, args);

            // Let Forge supply spell faces valid for this effect. Only accept
            // the optional cast when the shared payment planner can fund it.
            var card = args[4];
            if (card.Reference == null || GaleReplayPreference(Name(card)) == 0)
                return JHostResult.Complete(JValue.I(0));
            var options = Items(S("forge/game/ability/AbilityUtils", "getBasicSpellsFromPlayEffect",
                "(" + BotCard + BotPlayer + ")Ljava/util/List;", card, g.Players[seat]));
            bool affordable = options.Any(spell => CanFundVariant(spell, seat) && SelectTargets(spell));
            return JHostResult.Complete(JValue.I(affordable ? 1 : 0));
        });
    }
}
