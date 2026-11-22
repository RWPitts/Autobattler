using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// A hand-made enemy team of the Act. Plain data; the game layer builds it from an asset. The stage only matters
    /// for normal groups (an elite or boss group is drawn from its own pool whatever the stage says).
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
