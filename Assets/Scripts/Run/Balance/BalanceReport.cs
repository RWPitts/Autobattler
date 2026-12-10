using System;
using System.Collections.Generic;
using System.Text;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The balance report as text: the unit stats, the duel matrix, the equal-tier-points and equal-size matchups, the expected
    /// gold, tier points and unit level by floor and how hard every enemy group is against its target band on the first and last floor of its stage.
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

            var tiers = new TierMatchups(fights);
            AddEqualTierPoints(text, tiers);
            AddSameSizeTeams(text, tiers);
            AddEconomy(text, new DiceBoards(units));
            var checker = new GroupBalanceChecker(fights);
            AddGroups(text, checker.CheckAll(groups));
            AddEnemyLimits(text, groups);
            AddFormationCheck(text, new FormationCheck(fights).CheckAll(groups));
            AddDiceEconomy(text);
            AddRandomBoardCheck(text, new RandomBoardCheck(fights).CheckAll(groups));
            return text.ToString();
        }

        private static void AddUnits(StringBuilder text, UnitCatalog units, BalanceFights fights)
        {
            text.AppendLine().AppendLine("== Units (level 1) ==");
            text.AppendLine(Pad("class", 10) + Pad("tier", 5) + Pad("hp", 6) + Pad("dmg", 6) + Pad("armor", 6) + Pad("res", 5)
                + Pad("rng", 5) + Pad("atk", 5) + Pad("mana", 6) + "ability");
            foreach (CatalogEntry entry in units.Entries)
            {
                UnitDefinition unit = fights.DefinitionOf(entry);
                string damageType = unit.AttackDamageType == DamageType.Magic ? "m" : string.Empty;
                text.AppendLine(Pad(entry.Class.ToString(), 10) + Pad(entry.Tier.ToString(), 5) + Pad(unit.MaxHp.ToString(), 6)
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
                    case AbilityEffectKind.Push:
                        parts.Add("push " + effect.Amount + AreaText(effect));
                        break;
                    case AbilityEffectKind.Charm:
                        parts.Add("charm " + effect.Amount + AreaText(effect));
                        break;
                    case AbilityEffectKind.Chill:
                        parts.Add("chill " + effect.Amount + AreaText(effect));
                        break;
                    case AbilityEffectKind.Burn:
                        parts.Add("burn" + AreaText(effect));
                        break;
                    case AbilityEffectKind.DrainMana:
                        parts.Add("drain mana" + AreaText(effect));
                        break;
                    case AbilityEffectKind.ManaBlock:
                        parts.Add("mana block " + effect.Amount + AreaText(effect));
                        break;
                    case AbilityEffectKind.Arc:
                        parts.Add("arc " + effect.Amount + " magic");
                        break;
                    case AbilityEffectKind.Lifesteal:
                        parts.Add("lifesteal " + effect.Amount + "%");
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
                case AbilityArea.AroundCaster:
                    return " self r" + effect.Radius;
                default:
                    return effect.Radius > 0 ? " r" + effect.Radius : string.Empty;
            }
        }

        private static void AddDuels(StringBuilder text, DuelMatrix matrix)
        {
            text.AppendLine().AppendLine("== Duels at level " + matrix.Rank + " (row beats column: wins-losses of " + BalanceRules.TRIALS + " trials) ==");
            var header = new StringBuilder(Pad(string.Empty, 10));
            foreach (CatalogEntry entry in matrix.Entries)
            {
                header.Append(Pad(entry.Class.ToString().Substring(0, 3), CELL_WIDTH));
            }

            text.AppendLine(header.ToString() + "duels won");
            for (int a = 0; a < matrix.Entries.Count; a++)
            {
                var row = new StringBuilder(Pad(matrix.Entries[a].Class + " " + matrix.Entries[a].Tier, 10));
                for (int b = 0; b < matrix.Entries.Count; b++)
                {
                    row.Append(Pad(a == b ? "-" : matrix.Result(a, b).ToString(), CELL_WIDTH));
                }

                text.AppendLine(row.ToString() + matrix.DuelsWon(a) + " of " + matrix.OpponentCount);
            }
        }

        private static void AddEqualTierPoints(StringBuilder text, TierMatchups tiers)
        {
            text.AppendLine().AppendLine("== Equal tier points: tier 3 unit at level 1 vs tier 1 unit trained with two copies (3 points each) ==");
            AddMatchups(text, tiers.DearRankOneVsCheapTrained());
            text.AppendLine().AppendLine("== Equal tier points: one unit vs copies of a tier 1 unit (3 vs 3 copies, 2 vs 2 copies), all at level 1 ==");
            AddMatchups(text, tiers.OneUnitVsCheapCopies());
        }

        private static void AddMatchups(StringBuilder text, List<TierMatchup> matchups)
        {
            int won = 0;
            foreach (TierMatchup matchup in matchups)
            {
                text.AppendLine(Pad(matchup.Label, 34) + matchup.Tally + (matchup.Tally.IsWon ? "  won" : string.Empty));
                won += matchup.Tally.IsWon ? 1 : 0;
            }

            text.AppendLine("won " + won + " of " + matchups.Count);
        }

        private static void AddSameSizeTeams(StringBuilder text, TierMatchups tiers)
        {
            text.AppendLine().AppendLine("== Same-size, same-level teams by tier (first beats second: wins-losses) ==");
            foreach (int rank in COMPARED_RANKS)
            {
                for (int size = MIN_TEAM_SIZE; size <= MAX_TEAM_SIZE; size++)
                {
                    text.AppendLine(Pad(size + " units, level " + rank, 18)
                        + Pad("t3 vs t1 " + Show(tiers.TierTeams(3, 1, size, rank)), 18)
                        + Pad("t2 vs t1 " + Show(tiers.TierTeams(2, 1, size, rank)), 18)
                        + "t3 vs t2 " + Show(tiers.TierTeams(3, 2, size, rank)));
                }
            }
        }

        private static string Show(TrialTally? tally)
        {
            return tally.HasValue ? tally.Value.ToString() + (tally.Value.IsWon ? "*" : string.Empty) : "n/a";
        }

        private static void AddEconomy(StringBuilder text, DiceBoards diceBoards)
        {
            text.AppendLine().AppendLine("== Expected gold and tier points by floor (every earlier floor a won fight; tier points: the mean of the "
                + BalanceRules.RANDOM_BOARDS + " simulated Dice boards; the Act's board size) ==");
            text.AppendLine(Pad("floor", 7) + Pad("gold", 7) + Pad("tier pts", 11) + Pad("board", 7) + Pad("fight xp", 10) + "level");
            for (int floor = 1; floor <= RunRules.BOSS_FLOOR; floor++)
            {
                text.AppendLine(Pad(floor.ToString(), 7) + Pad(BalanceEconomy.GoldBeforeFloor(floor).ToString(), 7)
                    + Pad(diceBoards.TierPointsAtFloor(floor).ToString(), 11) + Pad(BalanceEconomy.BoardSizeAtFloor(floor).ToString(), 7)
                    + Pad(BalanceEconomy.FightXpBeforeFloor(floor).ToString(), 10) + RunRules.ExpectedLevelAtFloor(floor));
            }

            text.AppendLine("fight xp: a unit fielded since floor 1 that won every fight (" + BalanceRules.WON_FIGHT_UNIT_XP + " XP each times the Act's scale of "
                + RunRules.ActXpScale(RunRules.CURRENT_ACT) + ", every earlier floor a fight). level: a spread team's expected level (from "
                + RunRules.ActStartingLevel(RunRules.CURRENT_ACT) + " on floor 1 to " + RunRules.ExpectedLevelAtFloor(RunRules.BOSS_FLOOR) + " at the boss).");
        }

        private static void AddGroups(StringBuilder text, List<GroupBalance> results)
        {
            text.AppendLine().AppendLine("== Enemy groups on the first and the last floor of their stage: tier points of the cheapest reference board that wins / expected tier points ==");
            text.AppendLine("(a group must sit in its band on both floors. Board units show class and level, with the training copies in brackets.)");
            text.AppendLine(Pad("group", 18) + Pad("threat", 16) + Pad("tier", 7) + Pad("band", 9) + Pad("floor", 6) + Pad("units", 6) + Pad("board", 6) + Pad("level", 7) + Pad("pts", 6) + Pad("win", 5)
                + Pad("ratio", 7) + Pad("", 4) + "cheapest winning board");
            int outside = 0;
            foreach (GroupBalance result in results)
            {
                string board = result.IsBeatable ? result.Win.Archetype.Name + ": " + BoardText(result.Win.Board) : "no reference board wins";
                text.AppendLine(Pad(result.Group.Id, 18) + Pad(result.Group.Threat.ToString(), 16) + Pad(result.Band.Tier.ToString(), 7) + Pad(result.Band.MinPercent + "-" + result.Band.MaxPercent, 9)
                    + Pad(result.Floor.ToString(), 6) + Pad(result.Group.PlacementsOn(result.Floor).Count.ToString(), 6) + Pad(result.BoardSize.ToString(), 6) + Pad(GroupRanks(result), 7)
                    + Pad(result.ExpectedTierPoints.ToString(), 6) + Pad(result.IsBeatable ? result.Win.TierPoints.ToString() : "-", 5)
                    + Pad(result.RatioPercent + "%", 7) + Pad(result.IsInBand ? "ok" : "OUT", 4) + board);
                outside += result.IsInBand ? 0 : 1;
            }

            text.AppendLine(outside == 0 ? "Every group is inside its band on both floors." : outside + " group floor(s) outside their band.");
        }

        private static void AddEnemyLimits(StringBuilder text, EnemyGroupCatalog groups)
        {
            text.AppendLine().AppendLine("== Enemy limits on every floor of a group's stage: levels at most the expected level + " + RunRules.ENEMY_LEVEL_MARGIN
                + "; units at most the board size (+" + RunRules.ELITE_BOSS_EXTRA_UNITS + " for elites and the boss) ==");
            text.AppendLine(Pad("floor", 7) + Pad("max level", 11) + Pad("max units", 11) + "max units (elite, boss)");
            for (int floor = 1; floor <= RunRules.BOSS_FLOOR; floor++)
            {
                text.AppendLine(Pad(floor.ToString(), 7) + Pad(EnemyLimits.MaxRankOnFloor(floor).ToString(), 11)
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
            text.AppendLine().AppendLine("== Formation check: the groups each formation loses to, at the expected tier points and levels of the floor ==");
            text.AppendLine("(the best board of any archetype worth up to the tier points, stood in the formation, must win it and its mirror image; every formation must lose to at least one group of every stage, on both floors)");
            int failed = 0;
            string lastHeading = string.Empty;
            foreach (FormationResult result in results)
            {
                string heading = result.Stage + ", floor " + result.Floor + " (tier points " + result.ExpectedTierPoints + ")";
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
            text.AppendLine().AppendLine("== Expected Dice economy by floor (every earlier floor a won fight; " + BalanceRules.RECRUIT_SPEND_PERCENT
                + "% of the income on recruiting, all of it on rethrows) ==");
            text.AppendLine(Pad("floor", 7) + Pad("gold", 7) + Pad("board", 7) + Pad("rethrows", 10) + "claims");
            for (int floor = 1; floor <= RunRules.BOSS_FLOOR; floor++)
            {
                text.AppendLine(Pad(floor.ToString(), 7) + Pad(DiceEconomy.GoldBeforeFloor(floor).ToString(), 7)
                    + Pad(DiceEconomy.BoardSizeAtFloor(floor).ToString(), 7) + Pad(DiceEconomy.RethrowsBeforeFloor(floor).ToString(), 10)
                    + DiceEconomy.ClaimsByFloor(floor));
            }

            text.AppendLine("gold and rethrows are totals by that floor's prep; claims: every roll so far (" + RunRules.DICE_FIRST_PREP_ROLLS
                + " at the first prep, then " + RunRules.DICE_ROLLS_PER_PREP + " per prep).");
        }

        private static void AddRandomBoardCheck(StringBuilder text, List<RandomBoardResult> results)
        {
            text.AppendLine().AppendLine("== Imperfect board check: " + BalanceRules.RANDOM_BOARDS + " Dice boards against every group, each in the " + BalanceRules.TRIALS + " trial formations ==");
            text.AppendLine("(a board is a random class rotation and " + RunRules.DICE_COUNT + " uncarved dice thrown on every prep so far, each throw claiming a random useful face "
                + "(on a full board a new unit of a higher tier than the lowest board unit replaces it), rethrown once while the rethrow gold lasts; "
                + "every group on a floor meets the same boards)");
            text.AppendLine(Pad("group", 18) + Pad("floor", 6) + Pad("won", 13) + Pad("drawn", 11) + Pad("min win", 9) + Pad("max draw", 10) + "result");
            int failed = 0;
            foreach (RandomBoardResult result in results)
            {
                text.AppendLine(Pad(result.Group.Id, 18) + Pad(result.Floor.ToString(), 6)
                    + Pad(result.Wins + "/" + result.Fights + " (" + result.WinPercent + "%)", 13) + Pad(result.Draws + " (" + result.DrawPercent + "%)", 11)
                    + Pad(result.MinWinPercent + "%", 9) + Pad(result.MaxDrawPercent + "%", 10) + (result.Passes ? "ok" : "FAIL"));
                failed += result.Passes ? 0 : 1;
            }

            text.AppendLine(failed == 0 ? "Dice boards win often enough against every group, with few draws, on both floors." : failed + " group floor(s) fail the imperfect board check.");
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
