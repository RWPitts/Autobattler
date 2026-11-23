using System;
using System.Collections.Generic;
using System.Text;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The balance report as text: the unit stats, the duel matrix, the equal-gold and equal-size matchups, the expected
    /// gold by floor and how hard every enemy group is against its target band. It fights with the game's class counters.
    /// </summary>
    public static class BalanceReport
    {
        private const int CELL_WIDTH = 7;
        private const int MIN_TEAM_SIZE = 3;
        private const int MAX_TEAM_SIZE = 6;
        private const int MAX_COMPARED_STAR = 2;

        public static string Build(UnitCatalog units, Func<string, UnitDefinition> definitionOf, EnemyGroupCatalog groups)
        {
            var fights = new BalanceFights(units, definitionOf, ClassCounters.BuildTable());
            var text = new StringBuilder();
            text.AppendLine("BALANCE REPORT");
            text.AppendLine("Fights use the game's class counters. The simulation has no random rule yet, so each of the "
                + BalanceRules.TRIALS + " trials of a matchup is a different formation of the same units; a matchup is won with "
                + BalanceRules.WIN_TRIALS + " or more of them (shown wins-losses, then draws if any).");
            AddUnits(text, units, fights);
            for (int star = 1; star <= MAX_COMPARED_STAR; star++)
            {
                AddDuels(text, new DuelMatrix(fights, star));
            }

            var costs = new CostMatchups(fights);
            AddEqualGold(text, costs);
            AddSameSizeTeams(text, costs);
            AddEconomy(text);
            var checker = new GroupBalanceChecker(fights);
            AddGroups(text, checker, checker.CheckAll(groups));
            return text.ToString();
        }

        private static void AddUnits(StringBuilder text, UnitCatalog units, BalanceFights fights)
        {
            text.AppendLine().AppendLine("== Units (1 star) ==");
            text.AppendLine(Pad("class", 10) + Pad("cost", 5) + Pad("hp", 6) + Pad("dmg", 6) + Pad("armor", 6) + Pad("res", 5)
                + Pad("rng", 5) + Pad("atk", 5) + Pad("mana", 6) + "ability");
            foreach (CatalogEntry entry in units.Entries)
            {
                UnitDefinition unit = fights.DefinitionOf(entry);
                string damageType = unit.AttackDamageType == DamageType.Magic ? "m" : string.Empty;
                text.AppendLine(Pad(entry.Class.ToString(), 10) + Pad(entry.Price.ToString(), 5) + Pad(unit.MaxHp.ToString(), 6)
                    + Pad(unit.AttackDamage + damageType, 6) + Pad(unit.Armor.ToString(), 6) + Pad(unit.MagicResist.ToString(), 5)
                    + Pad(unit.AttackRange.ToString(), 5) + Pad(unit.AttackInterval.ToString(), 5) + Pad(unit.MaxMana.ToString(), 6)
                    + AbilityText(unit.Ability));
            }
        }

        private static string AbilityText(AbilityDefinition ability)
        {
            if (ability == null)
            {
                return "none";
            }

            var parts = new List<string>();
            foreach (AbilityEffect effect in ability.Effects)
            {
                switch (effect.Kind)
                {
                    case AbilityEffectKind.Damage:
                        string type = effect.DamageType == DamageType.Magic ? " magic" : " phys";
                        parts.Add("dmg " + effect.Amount + type + (effect.Radius > 0 ? " r" + effect.Radius : string.Empty));
                        break;
                    case AbilityEffectKind.Heal:
                        parts.Add("heal " + effect.Amount);
                        break;
                    case AbilityEffectKind.Leap:
                        parts.Add("leap");
                        break;
                    case AbilityEffectKind.Stun:
                        parts.Add("stun " + effect.Amount);
                        break;
                    default:
                        parts.Add("root " + effect.Amount);
                        break;
                }
            }

            return string.Join(" + ", parts);
        }

        private static void AddDuels(StringBuilder text, DuelMatrix matrix)
        {
            text.AppendLine().AppendLine("== Duels at " + matrix.StarLevel + " star (row beats column: wins-losses of " + BalanceRules.TRIALS + " trials) ==");
            var header = new StringBuilder(Pad(string.Empty, 10));
            foreach (CatalogEntry entry in matrix.Entries)
            {
                header.Append(Pad(entry.Class.ToString().Substring(0, 3), CELL_WIDTH));
            }

            text.AppendLine(header.ToString() + "duels won");
            for (int a = 0; a < matrix.Entries.Count; a++)
            {
                var row = new StringBuilder(Pad(matrix.Entries[a].Class + " " + matrix.Entries[a].Price, 10));
                for (int b = 0; b < matrix.Entries.Count; b++)
                {
                    row.Append(Pad(a == b ? "-" : matrix.Result(a, b).ToString(), CELL_WIDTH));
                }

                text.AppendLine(row.ToString() + matrix.DuelsWon(a) + " of " + matrix.OpponentCount);
            }
        }

        private static void AddEqualGold(StringBuilder text, CostMatchups costs)
        {
            text.AppendLine().AppendLine("== Equal gold: 3 gold unit at 1 star vs 1 gold unit at 2 star (3 gold each) ==");
            AddMatchups(text, costs.DearOneStarVsCheapTwoStar());
            text.AppendLine().AppendLine("== Equal gold: one unit vs copies of a 1 gold unit (3 vs 3 copies, 2 vs 2 copies), all at 1 star ==");
            AddMatchups(text, costs.OneUnitVsCheapCopies());
        }

        private static void AddMatchups(StringBuilder text, List<CostMatchup> matchups)
        {
            int won = 0;
            foreach (CostMatchup matchup in matchups)
            {
                text.AppendLine(Pad(matchup.Label, 34) + matchup.Tally + (matchup.Tally.IsWon ? "  won" : string.Empty));
                won += matchup.Tally.IsWon ? 1 : 0;
            }

            text.AppendLine("won " + won + " of " + matchups.Count);
        }

        private static void AddSameSizeTeams(StringBuilder text, CostMatchups costs)
        {
            text.AppendLine().AppendLine("== Same-size, same-star teams by price (first beats second: wins-losses) ==");
            for (int star = 1; star <= MAX_COMPARED_STAR; star++)
            {
                for (int size = MIN_TEAM_SIZE; size <= MAX_TEAM_SIZE; size++)
                {
                    text.AppendLine(Pad(size + " units, " + star + " star", 18)
                        + Pad("3g vs 1g " + Show(costs.TierTeams(3, 1, size, star)), 18)
                        + Pad("2g vs 1g " + Show(costs.TierTeams(2, 1, size, star)), 18)
                        + "3g vs 2g " + Show(costs.TierTeams(3, 2, size, star)));
                }
            }
        }

        private static string Show(TrialTally? tally)
        {
            return tally.HasValue ? tally.Value.ToString() + (tally.Value.IsWon ? "*" : string.Empty) : "n/a";
        }

        private static void AddEconomy(StringBuilder text)
        {
            text.AppendLine().AppendLine("== Expected gold by floor (every earlier floor a won fight; " + BalanceRules.UNIT_SPEND_PERCENT + "% spent on units; board size without bought XP) ==");
            text.AppendLine(Pad("floor", 7) + Pad("gold", 7) + Pad("unit gold", 11) + "board");
            for (int floor = 1; floor <= RunRules.BOSS_FLOOR; floor++)
            {
                text.AppendLine(Pad(floor.ToString(), 7) + Pad(BalanceEconomy.GoldBeforeFloor(floor).ToString(), 7)
                    + Pad(BalanceEconomy.UnitGoldAtFloor(floor).ToString(), 11) + BalanceEconomy.BoardSizeAtFloor(floor));
            }
        }

        private static void AddGroups(StringBuilder text, GroupBalanceChecker checker, List<GroupBalance> results)
        {
            text.AppendLine().AppendLine("== Enemy groups: gold of the cheapest reference board that wins / expected unit gold at the group's middle floor ==");
            text.AppendLine("(first and last: the same ratio on the first and the last floor the group can appear on, for information; only the middle floor counts for the band.)");
            text.AppendLine(Pad("group", 18) + Pad("tier", 7) + Pad("floors", 8) + Pad("at", 4) + Pad("size", 5) + Pad("unit", 6) + Pad("win", 5)
                + Pad("ratio", 7) + Pad("band", 9) + Pad("", 4) + Pad("first", 7) + Pad("last", 7) + "cheapest winning board");
            int outside = 0;
            foreach (GroupBalance result in results)
            {
                IReadOnlyList<int> floors = BalanceEconomy.FloorsOf(result.Group);
                string range = floors.Count == 0 ? "-" : floors[0] + "-" + floors[floors.Count - 1];
                string board = result.IsBeatable ? result.Win.Archetype.Name + ": " + BoardText(result.Win.Board) : "no reference board wins";
                text.AppendLine(Pad(result.Group.Id, 18) + Pad(result.Band.Tier.ToString(), 7) + Pad(range, 8) + Pad(result.ReferenceFloor.ToString(), 4)
                    + Pad(result.BoardSize.ToString(), 5) + Pad(result.ExpectedUnitGold.ToString(), 6)
                    + Pad(result.IsBeatable ? result.Win.Gold.ToString() : "-", 5) + Pad(result.RatioPercent + "%", 7)
                    + Pad(result.Band.MinPercent + "-" + result.Band.MaxPercent, 9) + Pad(result.IsInBand ? "ok" : "OUT", 4)
                    + Pad(checker.RatioAtFloor(result.Group, floors[0]) + "%", 7) + Pad(checker.RatioAtFloor(result.Group, floors[floors.Count - 1]) + "%", 7) + board);
                outside += result.IsInBand ? 0 : 1;
            }

            text.AppendLine(outside == 0 ? "Every group is inside its band." : outside + " group(s) outside their band.");
        }

        private static string BoardText(IReadOnlyList<BoardUnit> board)
        {
            var parts = new List<string>();
            foreach (BoardUnit unit in board)
            {
                parts.Add(unit.Entry.Class.ToString().Substring(0, 3) + unit.StarLevel);
            }

            return string.Join(" ", parts);
        }

        private static string Pad(string value, int width)
        {
            return value.Length >= width ? value + " " : value.PadRight(width);
        }
    }
}
