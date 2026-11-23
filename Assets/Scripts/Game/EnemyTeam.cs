using System;
using System.Collections.Generic;
using System.Linq;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>One enemy team of the practice loop: its units, ranks and cells in rows 3 to 5.</summary>
    [Serializable]
    public sealed class EnemyTeam
    {
        [SerializeField, Tooltip("The enemy units. Cells are in rows 3 (front) to 5 (back), at the top of the board.")]
        private List<PlacementEntry> placements = new List<PlacementEntry>();

        public IReadOnlyList<PlacementEntry> Placements => placements;

        /// <summary>This team as it is on a floor of a group whose stage starts at <paramref name="firstFloor"/>: every unit at the rank it has there.</summary>
        public EnemyTeam AtFloor(int floor, int firstFloor)
        {
            var resolved = new EnemyTeam();
            foreach (PlacementEntry entry in placements)
            {
                resolved.placements.Add(entry.AtFloor(floor, firstFloor));
            }

            return resolved;
        }

        public TeamSetup ToTeamSetup()
        {
            return new TeamSetup(placements.Select(entry => entry.ToPlacement()));
        }
    }
}
