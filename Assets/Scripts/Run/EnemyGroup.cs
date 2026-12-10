using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// A hand-made enemy team of the Act. Plain data; the game layer builds it from an asset. The group has one
    /// <see cref="EnemyThreat"/>. Each unit lists the floor of the group's stage it joins on, its rank then and how fast it
    /// rises after that, so the group is as hard on the last floor as on the first. The stage picks the pool of a normal
    /// group (Early, Mid or Late) and of an elite (Early for floors 4 to 8, Late for floors 9 to 12); the boss ignores it.
    /// </summary>
    public sealed class EnemyGroup
    {
        private readonly EnemyPlacement[] placements;

        public EnemyGroup(string id, GroupKind kind, GroupStage stage, EnemyThreat threat, IEnumerable<EnemyPlacement> placements)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("An enemy group needs an id.", nameof(id));
            }

            if (kind == GroupKind.Elite && stage == GroupStage.Mid)
            {
                throw new ArgumentException("An elite group is in the Early pool (floors 4 to 8) or the Late pool (floors 9 to 12), not Mid.", nameof(stage));
            }

            this.placements = new List<EnemyPlacement>(placements).ToArray();
            if (this.placements.Length == 0)
            {
                throw new ArgumentException("An enemy group needs at least one unit.", nameof(placements));
            }

            Id = id;
            Kind = kind;
            Stage = stage;
            Threat = threat;
            ValidatePlacements();
        }

        public string Id { get; }
        public GroupKind Kind { get; }
        public GroupStage Stage { get; }
        public EnemyThreat Threat { get; }

        /// <summary>Every unit of the group, including the ones that join on a later floor of its stage.</summary>
        public IReadOnlyList<EnemyPlacement> Placements => placements;

        /// <summary>The first floor of the group's stage: the units with no join offset are there from this floor.</summary>
        public int FirstFloor => RunRules.FirstFloorOfGroup(Kind, Stage);

        /// <summary>The last floor of the group's stage.</summary>
        public int LastFloor => RunRules.LastFloorOfGroup(Kind, Stage);

        /// <summary>The level of one of the group's units on a floor: its authored rank, never above <see cref="RunRules.EnemyLevelCap"/>.</summary>
        public int RankAt(EnemyPlacement placement, int floor)
        {
            return Math.Min(placement.RankAt(floor, FirstFloor), RunRules.EnemyLevelCap(floor));
        }

        /// <summary>The units that have joined by a floor, in the group's order, cut to the first <see cref="RunRules.EnemyUnitLimit"/> of them.</summary>
        public List<EnemyPlacement> PlacementsOn(int floor)
        {
            int maxUnits = RunRules.EnemyUnitLimit(Kind, RunRules.CURRENT_ACT);
            var present = new List<EnemyPlacement>();
            foreach (EnemyPlacement placement in placements)
            {
                if (present.Count < maxUnits && placement.IsPresentOn(floor, FirstFloor))
                {
                    present.Add(placement);
                }
            }

            return present;
        }

        /// <summary>The group as team B for a fight on a floor: the units that have joined by then, each at the rank it has there.</summary>
        /// <param name="definitionOf">Turns a catalog id into the unit's stats (the game layer supplies it).</param>
        public TeamSetup BuildTeam(Func<string, UnitDefinition> definitionOf, int floor)
        {
            var team = new List<UnitPlacement>();
            foreach (EnemyPlacement placement in PlacementsOn(floor))
            {
                team.Add(new UnitPlacement(definitionOf(placement.UnitId), RankAt(placement, floor), placement.Cell));
            }

            return new TeamSetup(team);
        }

        private void ValidatePlacements()
        {
            var cells = new HashSet<Cell>();
            bool anyFromTheStart = false;
            foreach (EnemyPlacement placement in placements)
            {
                if (!cells.Add(placement.Cell))
                {
                    throw new ArgumentException("Two enemies share the cell " + placement.Cell + ".", "placements");
                }

                if (placement.JoinOffset > LastFloor - FirstFloor)
                {
                    throw new ArgumentException("An enemy joins after the last floor of the group's stage.", "placements");
                }

                anyFromTheStart |= placement.JoinOffset == 0;
            }

            if (!anyFromTheStart)
            {
                throw new ArgumentException("An enemy group needs at least one unit there from the first floor of its stage.", "placements");
            }
        }
    }
}
