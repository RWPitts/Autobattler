using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The formation check: no single formation may beat every group of a stage. For each stage (mid and late groups,
    /// early and late elites; the early groups are left out so the early game stays forgiving) and each of its two measured floors, every <see cref="ReferenceFormation"/> must
    /// lose to at least one group of the stage when a player has the tier points and the ranks the report expects on that
    /// floor. A formation beats a group when the board of some reference archetype, worth up to the expected tier points and
    /// stood in the formation, wins against it (and wins again mirrored left to right).
    /// </summary>
    public sealed class FormationCheck
    {
        private readonly BalanceFights fights;
        private readonly DiceBoards diceBoards;

        public FormationCheck(BalanceFights fights)
        {
            this.fights = fights;
            diceBoards = new DiceBoards(fights.Catalog);
        }

        /// <summary>True when a reference board worth up to the expected tier points of the floor, in this formation, beats the group as it is on that floor.</summary>
        public bool Beats(ReferenceFormation formation, EnemyGroup group, int floor)
        {
            TeamSetup enemy = fights.EnemyTeam(group, floor);
            int boardSize = BalanceEconomy.BoardSizeAtFloor(floor);
            int fightXp = BalanceEconomy.FightXpBeforeFloor(floor);
            int tierPoints = diceBoards.TierPointsAtFloor(floor);
            foreach (ReferenceArchetype archetype in ReferenceArchetype.All)
            {
                BoardUnit[] board = archetype.BoardWithin(fights.Catalog, boardSize, fightXp, tierPoints);
                if (board != null && fights.BeatsInFormation(board, enemy, formation))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Every formation on the first and last floor of every stage of the catalog (the boss is not a stage), stage by stage in catalog order.</summary>
        public List<FormationResult> CheckAll(EnemyGroupCatalog groups)
        {
            var results = new List<FormationResult>();
            foreach (FormationStage stage in Stages(groups))
            {
                foreach (int floor in BalanceEconomy.MeasuredFloorsOf(stage.Groups[0]))
                {
                    foreach (ReferenceFormation formation in ReferenceFormations.ALL)
                    {
                        var losesTo = new List<string>();
                        foreach (EnemyGroup group in stage.Groups)
                        {
                            if (!Beats(formation, group, floor))
                            {
                                losesTo.Add(group.Id);
                            }
                        }

                        results.Add(new FormationResult(stage.Name, floor, diceBoards.TierPointsAtFloor(floor), formation, losesTo));
                    }
                }
            }

            return results;
        }

        private static List<FormationStage> Stages(EnemyGroupCatalog groups)
        {
            var stages = new List<FormationStage>
            {
                new FormationStage("mid groups", groups.NormalGroups(GroupStage.Mid)),
                new FormationStage("late groups", groups.NormalGroups(GroupStage.Late)),
                new FormationStage("early elites", groups.EliteGroups(GroupStage.Early)),
                new FormationStage("late elites", groups.EliteGroups(GroupStage.Late)),
            };

            stages.RemoveAll(stage => stage.Groups.Count == 0);
            return stages;
        }

        private readonly struct FormationStage
        {
            public FormationStage(string name, IReadOnlyList<EnemyGroup> groups)
            {
                Name = name;
                Groups = groups;
            }

            public string Name { get; }
            public IReadOnlyList<EnemyGroup> Groups { get; }
        }
    }

    /// <summary>The groups of one stage that one formation loses to on one floor. The formation passes when there is at least one.</summary>
    public sealed class FormationResult
    {
        public FormationResult(string stage, int floor, int expectedTierPoints, ReferenceFormation formation, IReadOnlyList<string> losesTo)
        {
            Stage = stage;
            Floor = floor;
            ExpectedTierPoints = expectedTierPoints;
            Formation = formation;
            LosesTo = losesTo;
        }

        public string Stage { get; }
        public int Floor { get; }
        public int ExpectedTierPoints { get; }
        public ReferenceFormation Formation { get; }

        /// <summary>The ids of the groups of the stage that no reference board in this formation beats.</summary>
        public IReadOnlyList<string> LosesTo { get; }

        public bool Passes => LosesTo.Count > 0;
    }
}
