using Planeswalker.ForgeAot;

public sealed partial class HeadlessMatch
{
    const string ShadowheartName = "Shadowheart, Dark Justiciar";
    const string SacrificeDrawOutlet = "Greater Good";

    bool ShadowheartConsiderAction(JValue ability, string api, BotWindow window, int seat)
    {
        // Exclude situational actions before Forge quotes costs and target sets.
        if (api is not ("Draw" or "PutCounter" or "Mill" or "Fog" or "ChangeZone" or "PumpAll" or "GainLife")) return true;
        var source = C(ability, "getHostCard", "()" + BotCard);
        string name = Name(source);
        return (api, name) switch
        {
            ("Draw", ShadowheartName or SacrificeDrawOutlet) when B(ability, "isActivatedAbility") =>
                ShadowheartDrawWindow(ability, source, name == SacrificeDrawOutlet, window, seat),
            ("PutCounter", "Carrion Feeder" or "Spike Feeder" or "Unspeakable Symbol") =>
                window.CombatTrick,
            ("GainLife", "Spike Feeder") =>
                g.Life(seat) <= 8 && C(ability, "getActivationsThisTurn", "()I").Int == 0,
            ("Mill", "Altar of Dementia") => ShadowheartCanFinishWithMill(ability, source, seat),
            ("Fog", "Spore Frog") => ShadowheartNeedsFog(window, seat),
            ("ChangeZone", "Phyrexian Reclamation") =>
                window.StackEmpty && (window.OwnMain || !window.OwnTurn && window.Phase == "END_OF_TURN") &&
                g.Life(seat) >= 12,
            ("PumpAll", "Heroic Intervention") =>
                !window.StackEmpty && ShadowheartProtectedByIntervention(seat),
            _ => true
        };
    }

    int? ShadowheartPriorityScore(JValue ability, JValue card, string name, string api, BotWindow window, int seat)
    {
        if (name is "Master Chef" or ShadowheartName && window.StackEmpty && window.OwnMain &&
            B(card, "isCommander") && B(ability, "isSpell"))
        {
            // The Background grows every creature that enters while the commander is on the battlefield.
            if (name == "Master Chef") return 39;
            if (name == ShadowheartName) return 35;
        }

        return (api, name) switch
        {
            ("Draw", ShadowheartName or SacrificeDrawOutlet) when B(ability, "isActivatedAbility") => 29,
            ("Fog", "Spore Frog") => 105,
            ("GainLife", "Spike Feeder") => 52,
            ("PumpAll", "Heroic Intervention") => 65,
            ("ChangeZone", "Phyrexian Reclamation") => 26,
            ("Mill", "Altar of Dementia") =>
                Items(C(ability, "getTargets", "()Lforge/game/spellability/TargetChoices;")).Any(target =>
                    ReferenceEquals(target.Reference, g.Players[OpposingSeat(seat)].Reference)) ? 110 : 0,
            _ => null
        };
    }

    bool ShadowheartDrawWindow(JValue ability, JValue source, bool greaterGood, BotWindow window, int seat)
    {
        if (!window.StackEmpty || !(window.OwnMain && window.Phase == "MAIN2" ||
            !window.OwnTurn && window.Phase == "END_OF_TURN")) return false;
        if (g.Count(seat, "Hand") >= (greaterGood ? 3 : 5) ||
            C(ability, "getActivationsThisTurn", "()I").Int != 0) return false;

        int minimumPower = greaterGood ? 4 : 2;
        int remainingLibrary = g.Count(seat, "Library");
        if (remainingLibrary <= minimumPower) return false;
        foreach (var card in Zone(seat, "Battlefield"))
        {
            if (ReferenceEquals(card.Reference, source.Reference) || !B(card, "isCreature") ||
                B(card, "isCommander")) continue;
            int power = BotPower(card);
            if (power >= minimumPower && power < remainingLibrary && (B(card, "isToken") || BotCost(card) <= 2) &&
                ShadowheartCanSacrifice(card, ability)) return true;
        }
        return false;
    }

    IEnumerable<JValue>? ShadowheartSacrificeOrder(JValue ability, JValue[] legal, int seat)
    {
        if (legal.Length <= 1) return null;
        var source = C(ability, "getHostCard", "()" + BotCard);
        string name = Name(source);
        string api = BotApi(ability);
        if (api == "Mill" && name == "Altar of Dementia")
        {
            int remaining = g.Count(OpposingSeat(seat), "Library");
            // The payment chooser sees only targets Forge actually permits sacrificing.
            var finishers = legal.Where(card => !B(card, "isCommander") && BotPower(card) >= remaining).ToArray();
            return finishers.Length == 0 ? null : finishers.OrderBy(card => ShadowheartSacrificeValue(card));
        }
        if (api != "Draw" || name is not (ShadowheartName or SacrificeDrawOutlet)) return null;

        int minimum = name == SacrificeDrawOutlet ? 4 : 2;
        int remainingLibrary = g.Count(seat, "Library");
        var useful = legal.Where(card => !B(card, "isCommander") && (B(card, "isToken") || BotCost(card) <= 2))
            .Select(card => (Card: card, Power: BotPower(card)))
            .Where(entry => entry.Power >= minimum && entry.Power < remainingLibrary).ToArray();
        return useful.Length == 0 ? null : useful.OrderByDescending(entry =>
            entry.Power * 5 - ShadowheartSacrificeValue(entry.Card)).Select(entry => entry.Card);
    }

    int ShadowheartSacrificeValue(JValue card) =>
        (B(card, "isCommander") ? 90 : 0) + (B(card, "isToken") ? 0 : 12 + 3 * BotCost(card)) +
        BotPermanentValue(card) / 2;

    bool ShadowheartCanFinishWithMill(JValue ability, JValue source, int seat)
    {
        int remaining = g.Count(OpposingSeat(seat), "Library");
        if (remaining is <= 0 or > 24) return false;
        return Zone(seat, "Battlefield").Any(card => !ReferenceEquals(card.Reference, source.Reference) &&
            B(card, "isCreature") && !B(card, "isCommander") && BotPower(card) >= remaining &&
            ShadowheartCanSacrifice(card, ability));
    }

    bool ShadowheartCanSacrifice(JValue card, JValue ability) =>
        C(card, "canBeSacrificedBy", "(Lforge/game/spellability/SpellAbility;Z)Z", ability, JValue.I(0)).Int != 0;

    bool ShadowheartNeedsFog(BotWindow window, int seat)
    {
        if (!window.CombatTrick || window.OwnTurn) return false;
        var combat = C(g.Game, "getCombat", "()" + CombatObject);
        if (combat.Reference == null) return false;
        int life = g.Life(seat), damage = 0;
        foreach (var attacker in Items(C(combat, "getAttackers", "()Lforge/game/card/CardCollection;")))
        {
            var target = C(combat, "getDefenderByAttacker", "(" + BotCard + ")Lforge/game/GameEntity;", attacker);
            if (Seat(target) < 0 || !FriendlySeat(target, seat) ||
                C(combat, "isBlocked", "(" + BotCard + ")Z", attacker).Int != 0) continue;
            damage += BotPower(attacker) * (B(attacker, "hasDoubleStrike") ? 2 : 1);
            if (damage > 0 && (damage >= life || life - damage <= 5)) return true;
        }
        return false;
    }

    bool ShadowheartProtectedByIntervention(int seat)
    {
        var item = C(g.Stack, "peek", "()Lforge/game/spellability/SpellAbilityStackInstance;");
        var spell = C(item, "getSpellAbility", "()Lforge/game/spellability/SpellAbility;");
        if (FriendlySeat(C(spell, "getActivatingPlayer", "()" + BotPlayer), seat)) return false;
        for (var part = spell; part.Reference != null; part = C(part, "getSubAbility", "()Lforge/game/spellability/AbilitySub;"))
        {
            string effect = BotApi(part);
            if (effect is "DestroyAll" or "DamageAll") return true;
            if (effect is not ("Destroy" or "DealDamage" or "ChangeZone" or "GainControl") || !B(part, "usesTargeting")) continue;
            if (Items(C(part, "getTargets", "()Lforge/game/spellability/TargetChoices;")).Any(target =>
                BotIsCard(target) && BotOwns(target, seat) && B(target, "isInPlay"))) return true;
        }
        return false;
    }
}
