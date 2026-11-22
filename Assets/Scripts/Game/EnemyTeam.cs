using System;
using System.Collections.Generic;
using System.Linq;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>One enemy team of the practice loop: its units, star levels and cells in rows 3 to 5.</summary>
    [Serializable]
    public sealed class EnemyTeam
    {
        [SerializeField, Tooltip("The enemy units. Cells are in rows 3 (front) to 5 (back), at the top of the board.")]
        private List<PlacementEntry> placements = new List<PlacementEntry>();

        public IReadOnlyList<PlacementEntry> Placements => placements;

        public TeamSetup ToTeamSetup()
        {
            return new TeamSetup(placements.Select(entry => entry.ToPlacement()));
        }
    }
}
