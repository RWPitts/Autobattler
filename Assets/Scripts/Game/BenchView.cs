using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The 8 bench slots under the board. A slot shows the unit on it and tells the drag code which slot a pointer is
    /// over; it also plays the small motions of a unit arriving (pop, squash, star pips).
    /// </summary>
    public sealed class BenchView
    {
        private const string SELECTED_CLASS = "bench-slot--selected";
        private const string LIFTED_CLASS = "bench-slot--lifted";

        private readonly PracticeLoop loop;
        private readonly UnitSelection selection;
        private readonly PlacementSettings settings;
        private readonly VisualElement bench;
        private readonly SlotElements[] slots = new SlotElements[RunRules.BENCH_SLOTS];

        public BenchView(VisualElement root, PracticeLoop loop, UnitSelection selection, PlacementSettings settings)
        {
            this.loop = loop;
            this.selection = selection;
            this.settings = settings;
            bench = root.Q("bench");
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = new SlotElements(root.Q("bench-slot-" + i));
            }
        }

        /// <summary>The whole bench, for a shake.</summary>
        public VisualElement Element => bench;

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

        /// <summary>Where a bench slot is on the panel.</summary>
        public Rect RectOf(Slot slot)
        {
            return slots[slot.BenchIndex].Root.worldBound;
        }

        /// <summary>Marks one slot as where a dragged unit would land (green if allowed, red if not), or none (null).</summary>
        public void ShowDropTarget(Slot? target, bool isAllowed = true)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                VisualElement root = slots[i].Root;
                if (target.HasValue && target.Value.IsBench && target.Value.BenchIndex == i)
                {
                    root.style.borderTopColor = root.style.borderBottomColor = root.style.borderLeftColor = root.style.borderRightColor = settings.HighlightColor(isAllowed);
                    root.style.backgroundColor = settings.HighlightFill(isAllowed);
                }
                else
                {
                    root.style.borderTopColor = root.style.borderBottomColor = root.style.borderLeftColor = root.style.borderRightColor = StyleKeyword.Null;
                    root.style.backgroundColor = StyleKeyword.Null;
                }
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

        /// <summary>Hides or shows the unit on a slot (its shape and star pips), so an effect can bring it in later.</summary>
        public void SetHeld(Slot slot, bool isHeld)
        {
            Visibility visibility = isHeld ? Visibility.Hidden : Visibility.Visible;
            slots[slot.BenchIndex].Icon.style.visibility = visibility;
            slots[slot.BenchIndex].Pips.style.visibility = visibility;
        }

        /// <summary>The unit in a slot grows from nothing, a little past its size, and settles.</summary>
        public void PopIn(Slot slot, float delaySeconds = 0f)
        {
            SlotElements elements = slots[slot.BenchIndex];
            PanelMotion.Pop(elements.Icon, settings.PopSeconds, settings.PopOvershoot, delaySeconds);
        }

        /// <summary>The star pips of a slot pop in one after another, the first at once.</summary>
        public void PopPips(Slot slot, float staggerSeconds, float popSeconds, float overshoot)
        {
            VisualElement pips = slots[slot.BenchIndex].Pips;
            for (int i = 0; i < pips.childCount; i++)
            {
                PanelMotion.Pop(pips[i], popSeconds, overshoot, i * staggerSeconds);
            }
        }

        /// <summary>The unit in a slot squashes as if it had just landed.</summary>
        public void Squash(Slot slot)
        {
            PanelMotion.Squash(slots[slot.BenchIndex].Icon, settings.SquashSeconds, settings.SquashAmount);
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
