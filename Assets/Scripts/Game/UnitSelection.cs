using System;
using Autobattler.Run;

namespace Autobattler
{
    /// <summary>Which of the player's units (by slot) the inspector shows, if any.</summary>
    public sealed class UnitSelection
    {
        public event Action OnChanged;

        public bool HasSelection { get; private set; }

        /// <summary>The selected slot. Only meaningful while <see cref="HasSelection"/> is true.</summary>
        public Slot Slot { get; private set; }

        public void Select(Slot slot)
        {
            if (HasSelection && Slot.Equals(slot))
            {
                return;
            }

            HasSelection = true;
            Slot = slot;
            OnChanged?.Invoke();
        }

        public void Clear()
        {
            if (!HasSelection)
            {
                return;
            }

            HasSelection = false;
            OnChanged?.Invoke();
        }

        public bool IsSelected(Slot slot)
        {
            return HasSelection && Slot.Equals(slot);
        }
    }
}
