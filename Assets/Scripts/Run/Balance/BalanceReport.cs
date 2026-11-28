using System;
using System.Collections.Generic;
using System.Text;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The balance report as text: the unit stats, the duel matrix, the equal-gold and equal-size matchups, the expected
    /// gold and unit rank by floor and how hard every enemy group is against its target band on the first and last floor of its stage.
    /// </summary>
    public static class BalanceReport
    {
        private const int CELL_WIDTH = 7;
        private const int MIN_TEAM_SIZE = 3;
        private const int MAX_TEAM_SIZE = 6;
        private static readonly int[] COMPARED_RANKS = { 1, 4 };

        public static string Build(UnitCatalog units, Func<string, UnitDefinition> definitionOf, EnemyGroupCatalog groups)
        {
            var fights = new BalanceFights(units, definitionOf);
            var text = new StringBuilder();
            text.AppendLine("BALANCE REPORT");
            text.AppendLine("The simulation has no random rule yet, so each of the "
                + BalanceRules.TRIALS + " trials of a matchup is a different formation of the same units; a matchup is won with "
                + BalanceRules.WIN_TRIALS + " or more of them (shown wins-losses, then draws if any).");
            AddUnits(text, units, fights);
            foreach (int rank in COMPARED_RANKS)
            {
                AddDuels(text, new DuelMatrix(fights, rank));
            }

            var costs = new CostMatchups(fights);
            AddEqualGold(text, costs);
            AddSameSizeTeams(text, costs);
            AddEconomy(text);
            var checker = new GroupBalanceChecker(fights);
            AddGroups(text, checker.CheckAll(groups));
            AddEnemyLimits(text, groups);
            AddFormationCheck(text, new FormationCheck(fights).CheckAll(groups));
            List<RandomBoardResult> shopResults = new RandomBoardCheck(fights).CheckAll(groups);
            AddRandomBoardCheck(text, shopResults);
            AddDiceEconomy(text);
            AddDiceRandomBoardCheck(text, shopResults, new RandomBoardCheck(fights, RunMode.Dice).CheckAll(groups));
            return text.ToString();
        }

        private static void AddUnits(StringBuilder text, UnitCatalog units, BalanceFights fights)
        {
            text.AppendLine().AppendLine("== Units (rank 1) ==");
            text.AppendLine(Pad("class", 10) + Pad("cost", 5) + Pad("hp", 6) + Pad("dmg", 6) + Pad("armor", 6) + Pad("res", 5)
                + Pad("rng", 5) + Pad("atk", 5) + Pad("mana", 6) + "ability");
            foreach (CatalogEntry entry in units.Entries)
            {
                UnitDefinition unit = fights.DefinitionOf(entry);
                string damageType = unit.AttackDamageType == DamageType.Magic ? "m" : string.Empty;
                text.AppendLine(Pad(entry.Class.ToString(), 10) + Pad(entry.Price.ToString(), 5) + Pad(unit.MaxHp.ToString(), 6)
                    + Pad(unit.AttackDamage + damageType, 6) + Pad(unit.Armor.ToString(), 6) + Pad(unit.MagicResist.ToString(), 5)
                    + Pad(unit.AttackRange.ToString(), 5) + Pad(unit.AttackInterval.ToString(), 5) + Pad(unit.MaxMana.ToString(), 6)
                    + MoveText(unit));
            }
        }

        private static string MoveText(UnitDefinition unit)
        {
            if (unit.Ability != null || unit.Passive == UnitPassive.None)
            {
                return AbilityText(unit.Ability);
            }

            return unit.Passive + (unit.PassiveAmount > 0 ? " " + unit.PassiveAmount : string.Empty);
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
                        parts.Add("dmg " + effect.Amount + type + AreaText(effect));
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
                    case AbilityEffectKind.Shield:
                        parts.Add("shield " + effect.Amount + (ability.Targeting == AbilityTargeting.SelfAndAdjacentAllies ? " area" : string.Empty));
                        break;
                    case AbilityEffectKind.Hex:
                        parts.Add("hex " + effect.Amount);
                        break;
                    case AbilityEffectKind.Poison:
                        parts.Add("poison " + effect.Amount + " magic x" + SimulationRules.POISON_TICKS / SimulationRules.POISON_PULSE_TICKS + " r" + effect.Radius);
                        break;
                    case AbilityEffectKind.Summon:
                        parts.Add("summon " + effect.Summoned.MaxHp + " hp " + effect.Summoned.AttackDamage + " dmg " + effect.Summoned.Armor + " armor");
                        break;
                    case AbilityEffectKind.Swap:
                        parts.Add("swap");
                        break;
                    default:
                        parts.Add("root " + effect.Amount);
                        break;
                }
            }

            return string.Join(" + ", parts);
        }

        private static string AreaText(AbilityEffect effect)
        {
            switch (effect.Area)
            {
                case AbilityArea.Lane:
                    return " lane";
                case AbilityArea.Row:
                    return " row";
                default:
                    return effect.Radius > 0 ? " r" + effect.Radius : string.Empty;
            }
        }

        private static void AddDuels(StringBuilder text, DuelMatrix matrix)
        {
            text.AppendLine().AppendLine("== Duels at rank " + matrix.Rank + " (row beats column: wins-losses of " + BalanceRules.TRIALS + " trials) ==");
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
            text.AppendLine().AppendLine("== Equal gold: 3 gold unit at rank 1 vs 1 gold unit trained with two copies (3 gold each) ==");
            AddMatchups(text, costs.DearRankOneVsCheapTrained());
            text.AppendLine().AppendLine("== Equal gold: one unit vs copies of a 1 gold unit (3 vs 3 copies, 2 vs 2 copies), all at rank 1 ==");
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
            text.AppendLine().AppendLine("== Same-size, same-rank teams by price (first beats second: wins-losses) ==");
            foreach (int rank in COMPARED_RANKS)
            {
                for (int size = MIN_TEAM_SIZE; size <= MAX_TEAM_SIZE; size++)
                {
                    text.AppendLine(Pad(size + " units, rank " + rank, 18)
                        + Pad("3g vs 1g " + Show(costs.TierTeams(3, 1, size, rank)), 18)
                        + Pad("2g vs 1g " + Show(costs.TierTeams(2, 1, size, rank)), 18)
                        + "3g vs 2g " + Show(costs.TierTeams(3, 2, size, rank)));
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
            text.AppendLine(Pad("floor", 7) + Pad("gold", 7) + Pad("unit gold", 11) + Pad("board", 7) + Pad("fight xp", 10) + "rank");
            for (int floor = 1; floor <= RunRules.BOSS_FLOOR; floor++)
            {
                text.AppendLine(Pad(floor.ToString(), 7) + Pad(BalanceEconomy.GoldBeforeFloor(floor).ToString(), 7)
                    + Pad(BalanceEconomy.UnitGoldAtFloor(floor).ToString(), 11) + Pad(BalanceEconomy.BoardSizeAtFloor(floor).ToString(), 7)
                    + Pad(BalanceEconomy.FightXpBeforeFloor(floor).ToString(), 10) + BalanceEconomy.FieldedUnitRankAtFloor(floor));
            }

            text.AppendLine("rank: a unit fielded since floor 1 that won every fight (" + BalanceRules.WON_FIGHT_UNIT_XP + " XP each, every earlier floor a fight), no training copies. "
                + "Rank at the Act 1 boss: " + BalanceEconomy.FieldedUnitRankAtFloor(RunRules.BOSS_FLOOR) + " here, "
                + UnitXp.RankFor(BalanceRules.TYPICAL_PATH_FIGHTS * BalanceRules.WON_FIGHT_UNIT_XP) + " on a typical path of "
                + BalanceRules.TYPICAL_PATH_FIGHTS + " fights (GDD target: about 4).");
        }

        private static void AddGroups(StringBuilder text, List<GroupBalance> results)
        {
            text.AppendLine().AppendLine("== Enemy groups on the first and the last floor of their stage: gold of the cheapest reference board that wins / expected unit gold ==");
            text.AppendLine("(a group must sit in its band on both floors. Board units show class and rank, with the training copies bought in brackets.)");
            text.AppendLine(Pad("group", 18) + Pad("threat", 16) + Pad("tier", 7) + Pad("band", 9) + Pad("floor", 6) + Pad("units", 6) + Pad("board", 6) + Pad("rank", 5) + Pad("unit", 6) + Pad("win", 5)
                + Pad("ratio", 7) + Pad("", 4) + "cheapest winning board");
            int outside = 0;
            foreach (GroupBalance result in results)
            {
                string board = result.IsBeatable ? result.Win.Archetype.Name + ": " + BoardText(result.Win.Board) : "no reference board wins";
                text.AppendLine(Pad(result.Group.Id, 18) + Pad(result.Group.Threat.ToString(), 16) + Pad(result.Band.Tier.ToString(), 7) + Pad(result.Band.MinPercent + "-" + result.Band.MaxPercent, 9)
                    + Pad(result.Floor.ToString(), 6) + Pad(result.Group.PlacementsOn(result.Floor).Count.ToString(), 6) + Pad(result.BoardSize.ToString(), 6) + Pad(GroupRanks(result), 5)
                    + Pad(result.ExpectedUnitGold.ToString(), 6) + Pad(result.IsBeatable ? result.Win.Gold.ToString() : "-", 5)
                    + Pad(result.RatioPercent + "%", 7) + Pad(result.IsInBand ? "ok" : "OUT", 4) + board);
                outside += result.IsInBand ? 0 : 1;
            }

            text.AppendLine(outside == 0 ? "Every group is inside its band on both floors." : outside + " group floor(s) outside their band.");
        }

        private static void AddEnemyLimits(StringBuilder text, EnemyGroupCatalog groups)
        {
            text.AppendLine().AppendLine("== Enemy limits on every floor of a group's stage: ranks at most the expected rank + " + EnemyLimits.RANK_MARGIN
                + "; units at most the board size (+" + EnemyLimits.BOSS_AND_ELITE_EXTRA_UNITS + " for elites and the boss) ==");
            text.AppendLine(Pad("floor", 7) + Pad("max rank", 10) + Pad("max units", 11) + "max units (elite, boss)");
            for (int floor = 1; floor <= RunRules.BOSS_FLOOR; floor++)
            {
                text.AppendLine(Pad(floor.ToString(), 7) + Pad(EnemyLimits.MaxRankOnFloor(floor).ToString(), 10)
                    + Pad(EnemyLimits.MaxUnitsOnFloor(GroupKind.Normal, floor).ToString(), 11) + EnemyLimits.MaxUnitsOnFloor(GroupKind.Elite, floor));
            }

            var violations = new List<string>();
            foreach (EnemyGroup group in groups.Groups)
            {
                violations.AddRange(EnemyLimits.Violations(group));
            }

            foreach (string violation in violations)
            {
                text.AppendLine("OVER " + violation);
            }

            text.AppendLine(violations.Count == 0 ? "Every group keeps to the limits on every floor of its stage." : violations.Count + " limit(s) broken.");
        }

        private static void AddFormationCheck(StringBuilder text, List<FormationResult> results)
        {
            text.AppendLine().AppendLine("== Formation check: the groups each formation loses to, at the expected unit gold and ranks of the floor ==");
            text.AppendLine("(the best board of any archetype spent up to the unit gold, stood in the formation, must win it and its mirror image; every formation must lose to at least one group of every stage, on both floors)");
            int failed = 0;
            string lastHeading = string.Empty;
            foreach (FormationResult result in results)
            {
                string heading = result.Stage + ", floor " + result.Floor + " (unit gold " + result.ExpectedUnitGold + ")";
                if (heading != lastHeading)
                {
                    text.AppendLine(heading);
                    lastHeading = heading;
                }

                text.AppendLine("  " + Pad(ReferenceFormations.NameOf(result.Formation), 13) + Pad(result.Passes ? "ok" : "BEATS ALL", 11)
                    + "loses to " + (result.Passes ? string.Join(", ", result.LosesTo) : "none"));
                failed += result.Passes ? 0 : 1;
            }

            text.AppendLine(failed == 0 ? "Every formation loses to at least one group in every stage, on both floors." : failed + " formation(s) beat every group of a stage.");
        }

        private static void AddDiceEconomy(StringBuilder text)
        {
            text.AppendLine().AppendLine("== Expected Dice economy by floor (every earlier floor a won fight; " + BalanceRules.DICE_XP_SPEND_PERCENT + "% of the gold on XP, the rest on rethrows) ==");
            text.AppendLine(Pad("floor", 7) + Pad("gold", 7) + Pad("xp bought", 11) + Pad("level", 7) + Pad("board", 7) + Pad("rethrows", 10) + "claims");
            for (int floor = 1; floor <= RunRules.BOSS_FLOOR; floor++)
            {
                text.AppendLine(Pad(floor.ToString(), 7) + Pad(DiceEconomy.GoldBeforeFloor(floor).ToString(), 7)
                    + Pad(DiceEconomy.XpBoughtBeforeFloor(floor).ToString(), 11) + Pad(DiceEconomy.PartyLevelAtFloor(floor).ToString(), 7)
                    + Pad(DiceEconomy.BoardSizeAtFloor(floor).ToString(), 7) + Pad(DiceEconomy.RethrowsBeforeFloor(floor).ToString(), 10)
                    + DiceEconomy.ClaimsByFloor(floor));
            }

            text.AppendLine("gold, xp bought and rethrows are totals by that floor's prep; claims: every roll so far (" + RunRules.DICE_FIRST_PREP_ROLLS
                + " at the first prep, then " + RunRules.DICE_ROLLS_PER_PREP + " per prep).");
        }

        /// <summary>Report-only: the Dice boards' results next to the shop boards' on every group floor; nothing here fails a test.</summary>
        private static void AddDiceRandomBoardCheck(StringBuilder text, List<RandomBoardResult> shopResults, List<RandomBoardResult> diceResults)
        {
            text.AppendLine().AppendLine("== Imperfect board check (Dice mode): " + BalanceRules.RANDOM_BOARDS + " Dice boards against every group, next to the shop's random boards ==");
            text.AppendLine("(a board is a random class rotation and " + RunRules.DICE_COUNT + " uncarved dice thrown on every prep so far, each throw claiming a random useful face "
                + "(on a full board a new unit costing more than the cheapest board unit replaces it), "
                + "rethrown once while the rethrow gold lasts; the same seeds as the shop's boards)");
            text.AppendLine(Pad("group", 18) + Pad("floor", 6) + Pad("dice won", 10) + Pad("dice drawn", 12) + Pad("shop won", 10) + Pad("shop drawn", 12) + Pad("min win", 9) + "dice result");
            int failed = 0;
            for (int i = 0; i < diceResults.Count; i++)
            {
                RandomBoardResult dice = diceResults[i];
                RandomBoardResult shop = shopResults[i];
                text.AppendLine(Pad(dice.Group.Id, 18) + Pad(dice.Floor.ToString(), 6)
                    + Pad(dice.WinPercent + "%", 10) + Pad(dice.DrawPercent + "%", 12) + Pad(shop.WinPercent + "%", 10) + Pad(shop.DrawPercent + "%", 12)
                    + Pad(dice.MinWinPercent + "%", 9) + (dice.Passes ? "ok" : "FAIL"));
                failed += dice.Passes ? 0 : 1;
            }

            text.AppendLine(failed == 0 ? "Dice boards pass the imperfect board check on every group floor." : failed + " group floor(s) fail the imperfect board check in Dice mode (report only).");
        }

        private static void AddRandomBoardCheck(StringBuilder text, List<RandomBoardResult> results)
        {
            text.AppendLine().AppendLine("== Imperfect board check: " + BalanceRules.RANDOM_BOARDS + " random boards against every group, each in the " + BalanceRules.TRIALS + " trial formations ==");
            text.AppendLine("(a board is a random class rotation, shop cards rolled at the party level's odds, every new unit that fits the expected unit gold bought until the board is full, "
                + "and the gold left spent on training copies of random units; every group on a floor meets the same boards)");
            text.AppendLine(Pad("group", 18) + Pad("floor", 6) + Pad("won", 13) + Pad("drawn", 11) + Pad("min win", 9) + Pad("max draw", 10) + "result");
            int failed = 0;
            foreach (RandomBoardResult result in results)
            {
                text.AppendLine(Pad(result.Group.Id, 18) + Pad(result.Floor.ToString(), 6)
                    + Pad(result.Wins + "/" + result.Fights + " (" + result.WinPercent + "%)", 13) + Pad(result.Draws + " (" + result.DrawPercent + "%)", 11)
                    + Pad(result.MinWinPercent + "%", 9) + Pad(result.MaxDrawPercent + "%", 10) + (result.Passes ? "ok" : "FAIL"));
                failed += result.Passes ? 0 : 1;
            }

            text.AppendLine(failed == 0 ? "Random boards win often enough against every group, with few draws, on both floors." : failed + " group floor(s) fail the imperfect board check.");
        }

        /// <summary>The ranks of the group's units on the floor: one number when they all share it, else lowest-highest.</summary>
        private static string GroupRanks(GroupBalance result)
        {
            int lowest = SimulationRules.MAX_RANK;
            int highest = 1;
            foreach (EnemyPlacement placement in result.Group.PlacementsOn(result.Floor))
            {
                int rank = result.Group.RankAt(placement, result.Floor);
                lowest = Math.Min(lowest, rank);
                highest = Math.Max(highest, rank);
            }

            return lowest == highest ? lowest.ToString() : lowest + "-" + highest;
        }

        private static string BoardText(IReadOnlyList<BoardUnit> board)
        {
            var parts = new List<string>();
            foreach (BoardUnit unit in board)
            {
                parts.Add(unit.Entry.Class.ToString().Substring(0, 3) + unit.Rank + (unit.Copies > 0 ? "(" + unit.Copies + ")" : string.Empty));
            }

            return string.Join(" ", parts);
        }

        private static string Pad(string value, int width)
        {
            return value.Length >= width ? value + " " : value.PadRight(width);
        }
    }
}
