using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>The 8 bench slots under the board. A slot shows the unit on it and tells the drag code which slot a pointer is over.</summary>
    public sealed class BenchView
    {
        private const string SELECTED_CLASS = "bench-slot--selected";
        private const string TARGET_CLASS = "bench-slot--target";
        private const string LIFTED_CLASS = "bench-slot--lifted";

        private readonly PracticeLoop loop;
        private readonly UnitSelection selection;
        private readonly SlotElements[] slots = new SlotElements[RunRules.BENCH_SLOTS];

        public BenchView(VisualElement root, PracticeLoop loop, UnitSelection selection)
        {
            this.loop = loop;
            this.selection = selection;
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = new SlotElements(root.Q("bench-slot-" + i));
            }
        }

        /// <summary>Finds the bench slot under a panel point.</summary>
        public bool TryGetSlot(Vector2 panelPoint, out Slot slot)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].Root.worldBound.Contains(panelPoint))
                {
                    slot = Slot.Bench(i);
                    return true;
                }
            }

            slot = default;
            return false;
        }

        /// <summary>Marks one slot as the place a dragged unit would land, or none (null).</summary>
        public void ShowDropTarget(Slot? target)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].Root.EnableInClassList(TARGET_CLASS, target.HasValue && target.Value.IsBench && target.Value.BenchIndex == i);
            }
        }

        /// <summary>Fades the unit on a slot while it is being dragged away, or restores all (null).</summary>
        public void ShowLifted(Slot? lifted)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].Root.EnableInClassList(LIFTED_CLASS, lifted.HasValue && lifted.Value.IsBench && lifted.Value.BenchIndex == i);
            }
        }

        public void Refresh()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                Slot slot = Slot.Bench(i);
                OwnedUnit unit = loop.State.Roster.Get(slot);
                SlotElements elements = slots[i];
                elements.Root.EnableInClassList(SELECTED_CLASS, selection.IsSelected(slot));

                if (unit == null)
                {
                    UnitIcons.ClearShape(elements.Icon);
                    UnitIcons.ShowStars(elements.Pips, 0);
                    continue;
                }

                UnitIcons.ShowShape(elements.Icon, loop.Catalog.Get(unit.Entry.Id).BodySprite, loop.PlayerColor);
                UnitIcons.ShowStars(elements.Pips, unit.StarLevel);
            }
        }

        private readonly struct SlotElements
        {
            public SlotElements(VisualElement root)
            {
                Root = root;
                Icon = root.Q("slot-icon");
                Pips = root.Q("slot-pips");
            }

            public VisualElement Root { get; }
            public VisualElement Icon { get; }
            public VisualElement Pips { get; }
        }
    }
}
