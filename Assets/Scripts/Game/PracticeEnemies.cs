using System;
using System.Collections.Generic;
using UnityEngine;

namespace Autobattler
{
    /// <summary>The enemy team of each round of the practice loop. After the last round's team, that team repeats.</summary>
    [CreateAssetMenu(fileName = "PracticeEnemies", menuName = "Autobattler/Practice Enemies")]
    public sealed class PracticeEnemies : ScriptableObject
    {
        [SerializeField, Tooltip("One team per round, weakest first. The last team repeats for every later round.")]
        private List<EnemyTeam> teams = new List<EnemyTeam>();

        public int Count => teams.Count;

        /// <summary>The team to fight in a round (1 is the first round).</summary>
        public EnemyTeam TeamForRound(int round)
        {
            if (round < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(round), "Rounds start at 1.");
            }

            if (teams.Count == 0)
            {
                throw new InvalidOperationException("The practice enemies " + name + " have no teams.");
            }

            return teams[Math.Min(round, teams.Count) - 1];
        }
    }
}
