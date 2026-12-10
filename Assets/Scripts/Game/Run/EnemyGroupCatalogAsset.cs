using System;
using System.Collections.Generic;
using System.Linq;
using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Every enemy group of the Act as assets, in a fixed order (the order is part of the run rules: the same seed picks
    /// the same groups only while it holds). Builds the run rules' <see cref="EnemyGroupCatalog"/> and finds a group's
    /// asset (its team with the unit sprites) by the group id the map stores.
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyGroupCatalog", menuName = "Autobattler/Run/Enemy Group Catalog")]
    public sealed class EnemyGroupCatalogAsset : ScriptableObject
    {
        [SerializeField, Tooltip("Every enemy group of the Act. The order is part of the rules: the same run seed gives the same map only while it stays the same.")]
        private List<EnemyGroupAsset> groups = new List<EnemyGroupAsset>();

        [SerializeField, Tooltip("Authored fights used by the first-run tutorial.")]
        private List<EnemyGroupAsset> tutorialGroups = new List<EnemyGroupAsset>();

        public IReadOnlyList<EnemyGroupAsset> Groups => groups;

        public EnemyGroupCatalog BuildCatalog()
        {
            var plain = new List<EnemyGroup>(groups.Count);
            foreach (EnemyGroupAsset group in groups.Concat(tutorialGroups))
            {
                if (group == null)
                {
                    throw new InvalidOperationException("The enemy group catalog " + name + " has an empty slot.");
                }

                plain.Add(group.ToGroup());
            }

            return new EnemyGroupCatalog(plain);
        }

        /// <summary>The asset of the group with this id.</summary>
        /// <exception cref="KeyNotFoundException">No group has this id.</exception>
        public EnemyGroupAsset Get(string id)
        {
            foreach (EnemyGroupAsset group in groups.Concat(tutorialGroups))
            {
                if (group != null && group.Id == id)
                {
                    return group;
                }
            }

            throw new KeyNotFoundException("The enemy group catalog " + name + " has no group with the id " + id + ".");
        }
    }
}
