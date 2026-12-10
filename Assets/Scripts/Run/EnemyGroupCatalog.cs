using System;
using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>
    /// Every enemy group of the Act, in a fixed order (the order is part of the rules: the same seed picks the same
    /// groups only while it holds). Normal groups are pooled by stage, elite groups by an early and a late pool, and the boss groups have one pool.
    /// </summary>
    public sealed class EnemyGroupCatalog
    {
        private readonly EnemyGroup[] groups;
        private readonly EnemyGroup[] tutorialGroups;

        public EnemyGroupCatalog(IEnumerable<EnemyGroup> groups)
        {
            var ids = new HashSet<string>();
            var list = new List<EnemyGroup>();
            var tutorials = new List<EnemyGroup>();
            foreach (EnemyGroup group in groups)
            {
                if (group == null || !ids.Add(group.Id))
                {
                    throw new ArgumentException("The enemy group catalog has a missing or repeated group.", nameof(groups));
                }

                (group.Kind == GroupKind.Tutorial ? tutorials : list).Add(group);
            }

            this.groups = list.ToArray();
            tutorialGroups = tutorials.ToArray();
        }

        public IReadOnlyList<EnemyGroup> Groups => groups;

        /// <summary>The group with this id, or null.</summary>
        public EnemyGroup Find(string id)
        {
            foreach (EnemyGroup group in groups)
            {
                if (group.Id == id)
                {
                    return group;
                }
            }

            foreach (EnemyGroup group in tutorialGroups)
            {
                if (group.Id == id)
                {
                    return group;
                }
            }

            return null;
        }

        public IReadOnlyList<EnemyGroup> NormalGroups(GroupStage stage)
        {
            return Select(GroupKind.Normal, group => group.Stage == stage);
        }

        /// <summary>The elite groups of one pool: Early for the elites of floors 4 to 8, Late for floors 9 to 12.</summary>
        public IReadOnlyList<EnemyGroup> EliteGroups(GroupStage stage)
        {
            return Select(GroupKind.Elite, group => group.Stage == stage);
        }

        public IReadOnlyList<EnemyGroup> BossGroups()
        {
            return Select(GroupKind.Boss, group => true);
        }

        private List<EnemyGroup> Select(GroupKind kind, Func<EnemyGroup, bool> matches)
        {
            var pool = new List<EnemyGroup>();
            foreach (EnemyGroup group in groups)
            {
                if (group.Kind == kind && matches(group))
                {
                    pool.Add(group);
                }
            }

            return pool;
        }
    }
}
