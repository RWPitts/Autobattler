using System.Collections.Generic;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Every visual effect of the game by name: the flipbook, its speed, size, tint and offset, and whether it loops.
    /// Units, statuses and events only name an entry (see <see cref="UnitEffects"/> and <see cref="EffectNames"/>), so a
    /// new unit picks from this list instead of needing code.
    /// </summary>
    [CreateAssetMenu(fileName = "EffectLibrary", menuName = "Autobattler/Effect Library")]
    public sealed class EffectLibrary : ScriptableObject
    {
        [SerializeField, Tooltip("The effects, each with a unique name.")]
        private List<EffectEntry> entries = new List<EffectEntry>();

        private Dictionary<string, EffectEntry> byName;

        public IReadOnlyList<EffectEntry> Entries => entries;

        /// <summary>Finds an effect by name. An empty or unknown name finds nothing, so a unit with no look for a moment simply shows none.</summary>
        public bool TryGet(string effectName, out EffectEntry entry)
        {
            if (string.IsNullOrEmpty(effectName))
            {
                entry = null;
                return false;
            }

            if (byName == null)
            {
                byName = new Dictionary<string, EffectEntry>();
                foreach (EffectEntry candidate in entries)
                {
                    byName[candidate.Name] = candidate;
                }
            }

            return byName.TryGetValue(effectName, out entry);
        }

        public bool Contains(string effectName)
        {
            return TryGet(effectName, out _);
        }

        private void OnEnable()
        {
            byName = null;
        }

        private void OnValidate()
        {
            byName = null;
        }
    }
}
