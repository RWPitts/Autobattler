using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// A hand-made enemy team of the Act. Plain data; the game layer builds it from an asset. The stage picks the pool of
    /// a normal group (Early, Mid or Late) and of an elite (Early for floors 4 to 8, Late for floors 9 to 12); the boss
    /// ignores it.
    /// </summary>
    public sealed class EnemyGroup
    {
        private readonly EnemyPlacement[] placements;

        public EnemyGroup(string id, GroupKind kind, GroupStage stage, IEnumerable<EnemyPlacement> placements)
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

            var cells = new HashSet<Cell>();
            foreach (EnemyPlacement placement in this.placements)
            {
                if (!cells.Add(placement.Cell))
                {
                    throw new ArgumentException("Two enemies share the cell " + placement.Cell + ".", nameof(placements));
                }
            }

            Id = id;
            Kind = kind;
            Stage = stage;
        }

        public string Id { get; }
        public GroupKind Kind { get; }
        public GroupStage Stage { get; }
        public IReadOnlyList<EnemyPlacement> Placements => placements;

        /// <summary>The group as team B for a fight.</summary>
        /// <param name="definitionOf">Turns a catalog id into the unit's stats (the game layer supplies it).</param>
        public TeamSetup BuildTeam(Func<string, UnitDefinition> definitionOf)
        {
            var team = new List<UnitPlacement>();
            foreach (EnemyPlacement placement in placements)
            {
                team.Add(new UnitPlacement(definitionOf(placement.UnitId), placement.StarLevel, placement.Cell));
            }

            return new TeamSetup(team);
        }
    }
}
