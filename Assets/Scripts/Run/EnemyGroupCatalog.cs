using System;
using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>
    /// Every enemy group of the Act, in a fixed order (the order is part of the rules: the same seed picks the same
    /// groups only while it holds). Normal groups are pooled by stage; elite and boss groups each have one pool.
    /// </summary>
    public sealed class EnemyGroupCatalog
    {
        private readonly EnemyGroup[] groups;

        public EnemyGroupCatalog(IEnumerable<EnemyGroup> groups)
        {
            var ids = new HashSet<string>();
            var list = new List<EnemyGroup>();
            foreach (EnemyGroup group in groups)
            {
                if (group == null || !ids.Add(group.Id))
                {
                    throw new ArgumentException("The enemy group catalog has a missing or repeated group.", nameof(groups));
                }

                list.Add(group);
            }

            this.groups = list.ToArray();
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

            return null;
        }

        public IReadOnlyList<EnemyGroup> NormalGroups(GroupStage stage)
        {
            return Select(GroupKind.Normal, group => group.Stage == stage);
        }

        public IReadOnlyList<EnemyGroup> EliteGroups()
        {
            return Select(GroupKind.Elite, group => true);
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
