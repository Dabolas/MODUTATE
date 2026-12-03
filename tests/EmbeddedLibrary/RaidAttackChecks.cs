using System;
using System.Diagnostics;
using System.Linq;
using Planeswalker.ForgeAot;
using Planeswalker.ForgeConsole;
using Planeswalker.TableHost;

internal static class RaidAttackChecks
{
    internal static int Run(CardDatabase database, byte[] types, byte[] messages)
    {
        const string card = "Lforge/game/card/Card;";
        const string player = "Lforge/game/player/Player;";
        const string combatType = "Lforge/game/combat/Combat;";
        var islands = new DuelDeck(Enumerable.Repeat("Island", 60).ToArray());
        var commander = DuelDeck.FromCommander(Enumerable.Repeat("Island", 99).ToArray(), new[] { "Ilsensine" });
        var match = HeadlessMatch.CreateArchenemy(database, types, messages, islands, commander,
            new[] { commander, commander }, new[] { "盖尔", "影心" }, 6142);
        bool verified = false;
        match.SetStops(new[] { "MAIN1" });
        match.FirstMainFixture = g => {
            g.Drain();
            foreach (int seat in Enumerable.Range(0, 4))
                g.Call(g.Zone(seat, "Battlefield"), "removeAllCards", "(Z)V", JValue.I(1));
            var boss = g.Players[1];
            var scheme = g.Card("Rotted Ones, Lay Siege", 1, "SchemeDeck");
            g.Call(boss, "setSchemeInMotion", "(Lforge/game/spellability/SpellAbility;" + card + ")V", default, scheme);
            g.Sba();
            g.Drain();
            var walker = g.Card("Elminster", 0, "Battlefield");
            var zombies = g.Rt.ListItems(g.Call(g.Zone(1, "Battlefield"), "getCards", "()Lforge/game/card/CardCollectionView;"))
                .Where(c => g.Call(c, "isToken", "()Z").Int != 0 && g.Call(g.Call(c, "getType", "()Lforge/card/CardTypeView;"), "hasSubtype", "(Ljava/lang/String;)Z", g.S("Zombie")).Int != 0).ToArray();
            if (zombies.Length != 3) throw new InvalidOperationException($"The scheme must create one Zombie per opposing player. Found {zombies.Length} on a battlefield of {g.Count(1, "Battlefield")} cards");
            var required = zombies.Select(c => g.Rt.ListItems(g.Static("forge/game/staticability/StaticAbilityMustAttack",
                "entitiesMustAttack", "(" + card + ")Ljava/util/List;", c)).Single()).ToArray();
            if (!new[] { 0, 2, 3 }.All(seat => required.Any(p => ReferenceEquals(p.Reference, g.Players[seat].Reference))))
                throw new InvalidOperationException("The scheme must assign the three Zombies to different heroes");
            var controller = g.Call(boss, "getController", "()Lforge/game/player/PlayerController;");
            var attackPhase = g.Enum("forge/game/phase/PhaseType", "COMBAT_DECLARE_ATTACKERS");
            JValue NewCombat(JValue leader)
            {
                g.Call(g.Phase, "devModeSet", "(Lforge/game/phase/PhaseType;" + player + ")V", attackPhase, leader);
                var combat = g.New("forge/game/combat/Combat", "(" + player + ")V", leader);
                g.Call(g.Phase, "setCombat", "(" + combatType + ")V", combat);
                return combat;
            }
            JValue Defender(JValue combat, JValue creature) =>
                g.Call(combat, "getDefenderByAttacker", "(" + card + ")Lforge/game/GameEntity;", creature);
            bool Valid(JValue combat) => g.Static("forge/game/combat/CombatUtil", "validateAttackers", "(" + combatType + ")Z", combat).Int != 0;
            foreach (int eligible in new[] { 3, 2 }) {
                for (int i = 0; i < zombies.Length; i++)
                    g.Call(zombies[i], "setSickness", "(Z)V", JValue.I(i < eligible ? 0 : 1));
                var combat = NewCombat(boss);
                if (!g.Rt.ListItems(g.Call(combat, "getDefenders", "()Lforge/util/collect/FCollectionView;"))
                        .Any(d => ReferenceEquals(d.Reference, walker.Reference)))
                    throw new InvalidOperationException("Elminster must also be an available defender");
                g.Call(controller, "declareAttackers", "(" + player + combatType + ")V", boss, combat);
                if (!Valid(combat))
                    throw new InvalidOperationException("Forge rejected the boss's attack");
                for (int i = 0; i < zombies.Length; i++) {
                    var defender = Defender(combat, zombies[i]);
                    if (!ReferenceEquals(defender.Reference, i < eligible ? required[i].Reference : null))
                        throw new InvalidOperationException("Incorrect declared defender for Zombie " + i);
                }
                Console.WriteLine($"Rotted Ones, Lay Siege: {eligible} eligible Zombies, each attacked its designated hero with Elminster in play");
            }
            // The raid takes separate turns. Exercise the same controllers under Forge's shared-turn variant as well.
            var rules = g.Call(g.Game, "getRules", "()Lforge/game/GameRules;");
            g.Call(rules, "addAppliedVariant", "(Lforge/game/GameType;)V", g.Enum("forge/game/GameType", "TwoHeadedGiant"));
            var humanAttacker = g.Card("Grizzly Bears", 0, "Battlefield");
            var middleAttacker = g.Card("Grizzly Bears", 2, "Battlefield");
            var forcedAttacker = g.Card("Juggernaut", 3, "Battlefield");
            foreach (var attacker in new[] { humanAttacker, middleAttacker, forcedAttacker })
                g.Call(attacker, "setSickness", "(Z)V", JValue.I(0));
            var shared = NewCombat(g.Players[0]);
            g.Call(shared, "addAttacker", "(" + card + "Lforge/game/GameEntity;)V", humanAttacker, boss);
            if (Valid(shared)) throw new InvalidOperationException("The human declaration alone must leave Juggernaut's requirement outstanding");
            foreach (int seat in new[] { 2, 3 }) {
                var ally = g.Players[seat];
                g.Call(g.Call(ally, "getController", "()Lforge/game/player/PlayerController;"), "declareAttackers", "(" + player + combatType + ")V", ally, shared);
                if (!ReferenceEquals(Defender(shared, humanAttacker).Reference, boss.Reference))
                    throw new InvalidOperationException("An ally changed the human's declared attacker");
                if (seat == 2 && Defender(shared, forcedAttacker).Reference != null)
                    throw new InvalidOperationException("The middle ally declared the last ally's Juggernaut");
            }
            if (!Valid(shared) || !ReferenceEquals(Defender(shared, forcedAttacker).Reference, boss.Reference))
                throw new InvalidOperationException("The final team declaration must include Juggernaut's required attack");
            Console.WriteLine("Shared combat: later ally declared its required attacker and preserved the human's attack");
            verified = true;
        };
        void Reply()
        {
            var v = match.View;
            bool accepted = v.choice is {} choice
                ? match.Submit(v.inputId, "choice", choice.options.Where(o => !o.disabled).Take(choice.min).Select(o => o.id).ToArray())
                : match.Submit(v.inputId, "ok");
            if (!accepted) throw new InvalidOperationException(v.prompt);
        }
        match.WaitForInlineInput = Reply;
        var timer = Stopwatch.StartNew();
        while (!verified && !match.Finished && timer.Elapsed < TimeSpan.FromMinutes(2)) {
            if (match.Waiting) Reply(); else match.Tick();
        }
        if (!verified) throw new InvalidOperationException("The boss did not finish declaring attackers: " + match.View.prompt);
        return 0;
    }
}
