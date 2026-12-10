using System;
using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// One hand-made enemy team of the Act as an asset: which stops can draw it (normal fights of a stage, elites or the
    /// boss) and its units, ranks and cells. <see cref="ToGroup"/> makes the run rules' plain <see cref="EnemyGroup"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyGroup", menuName = "Autobattler/Run/Enemy Group")]
    public sealed class EnemyGroupAsset : ScriptableObject
    {
        [SerializeField, Tooltip("Unique id of the group. The map and a saved run store it, so a save only loads while the id stays the same.")]
        private string id;

        [SerializeField, Tooltip("Which stops draw this group: normal fights, elites or the boss.")]
        private GroupKind kind;

        [SerializeField, Tooltip("For a normal group, the part of the Act it appears in: Early up to floor 4, Mid up to floor 9, Late after that. For an elite, its pool: Early for floors 4 to 8, Late for floors 9 to 12 (never Mid). The boss ignores it.")]
        private GroupStage stage;

        [SerializeField, Tooltip("What the group is built to do to the player's board. The map preview and the prep screen name it.")]
        private EnemyThreat threat;

        [SerializeField, Tooltip("The enemy units. Cells are in rows 3 (front) to 5 (back), at the top of the board. A unit's Join Offset says which floor of the stage it joins on.")]
        private EnemyTeam team = new EnemyTeam();

        public string Id => id;
        public GroupKind Kind => kind;
        public GroupStage Stage => stage;
        public EnemyThreat Threat => threat;
        public EnemyTeam Team => team;

        /// <summary>The group's team as it is on a floor: the units that have joined by then, cut to the Act's limit, each at the rank it has there.</summary>
        public EnemyTeam TeamOnFloor(int floor)
        {
            return team.AtFloor(floor, RunRules.FirstFloorOfGroup(kind, stage), RunRules.EnemyUnitLimit(kind, RunRules.CURRENT_ACT));
        }

        public EnemyGroup ToGroup()
        {
            var placements = new List<EnemyPlacement>();
            foreach (PlacementEntry entry in team.Placements)
            {
                if (entry.Unit == null)
                {
                    throw new InvalidOperationException("The enemy group " + name + " has a placement without a unit.");
                }

                placements.Add(new EnemyPlacement(entry.Unit.NameKey, entry.Rank, entry.RiseEvery, entry.RiseStep, entry.Cell, entry.JoinOffset));
            }

            return new EnemyGroup(id, kind, stage, threat, placements);
        }
    }
}
