using System.Collections.Generic;
using System.Linq;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>A matchup: the units of both teams with their ranks and cells, and the seed of the fight.</summary>
    [CreateAssetMenu(fileName = "BattleSetup", menuName = "Autobattler/Battle Setup")]
    public sealed class BattleSetup : ScriptableObject
    {
        [SerializeField, Tooltip("Seed of the fight. The same seed and teams always play out the same.")]
        private int seed = 1;

        [SerializeField, Tooltip("Team A, the player's side, in rows 0 to 2 at the bottom of the board.")]
        private List<PlacementEntry> teamA = new List<PlacementEntry>();

        [SerializeField, Tooltip("Team B, the enemy side, in rows 3 to 5 at the top of the board.")]
        private List<PlacementEntry> teamB = new List<PlacementEntry>();

        [SerializeField, Tooltip("Gives the units their capstone picks. Empty: no unit fights with a capstone.")]
        private CapstoneCatalogAsset capstones;

        public int Seed => seed;

        /// <summary>The capstones the units pick from; null when the setup names none.</summary>
        public CapstoneCatalogAsset Capstones => capstones;

        /// <summary>Every placement in simulation unit-id order: team A's in order, then team B's.</summary>
        public IReadOnlyList<PlacementEntry> GetPlacementsInIdOrder()
        {
            return teamA.Concat(teamB).ToList();
        }

        public BattleResult Simulate()
        {
            return BattleEngine.Simulate(seed, TeamA, TeamB);
        }

        /// <summary>Team A as the simulation places it, with the units' capstones.</summary>
        public TeamSetup TeamA => ToTeamSetup(teamA);

        /// <summary>Team B as the simulation places it, with the units' capstones.</summary>
        public TeamSetup TeamB => ToTeamSetup(teamB);

        private TeamSetup ToTeamSetup(List<PlacementEntry> entries)
        {
            return new TeamSetup(entries.Select(entry => entry.ToPlacement(capstones)));
        }
    }
}
