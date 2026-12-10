using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The 8 bench slots under the board. A slot shows the unit on it and tells the drag code which slot a pointer is
    /// over; it also plays the small motions of a unit arriving (pop, squash, rank badge).
    /// </summary>
    public sealed class BenchView
    {
        private const string SELECTED_CLASS = "bench-slot--selected";
        private const string LIFTED_CLASS = "bench-slot--lifted";
        private const string EMPTY_CLASS = "bench-slot--empty";
        private const string TRAINING_TARGET_CLASS = "training-target";

        private readonly PartyContext party;
        private readonly UnitSelection selection;
        private readonly PlacementSettings settings;
        private readonly VisualElement bench;
        private readonly SlotElements[] slots = new SlotElements[RunRules.BENCH_SLOTS];
        private Slot? trainingSource;

        public BenchView(VisualElement root, PartyContext party, UnitSelection selection, PlacementSettings settings)
        {
            this.party = party;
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

        public void ShowTrainingTargets(Slot? source)
        {
            trainingSource = source;
            for (int i = 0; i < slots.Length; i++)
            {
                RefreshTrainingTarget(i);
            }
        }

        private void RefreshTrainingTarget(int index)
        {
            bool canTrain = trainingSource.HasValue
                && party.State.CheckTrain(trainingSource.Value, Slot.Bench(index), out _) == PrepResult.Ok;
            slots[index].Root.EnableInClassList(TRAINING_TARGET_CLASS, canTrain);
        }

        /// <summary>Fades the unit on a slot while it is being dragged away, or restores all (null).</summary>
        public void ShowLifted(Slot? lifted)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].Root.EnableInClassList(LIFTED_CLASS, lifted.HasValue && lifted.Value.IsBench && lifted.Value.BenchIndex == i);
            }
        }

        /// <summary>Hides or shows the unit on a slot (its shape and rank badge), so an effect can bring it in later.</summary>
        public void SetHeld(Slot slot, bool isHeld)
        {
            Visibility visibility = isHeld ? Visibility.Hidden : Visibility.Visible;
            slots[slot.BenchIndex].Icon.style.visibility = visibility;
            slots[slot.BenchIndex].Rank.style.visibility = visibility;
        }

        /// <summary>The unit in a slot grows from nothing, a little past its size, and settles.</summary>
        public void PopIn(Slot slot, float delaySeconds = 0f)
        {
            SlotElements elements = slots[slot.BenchIndex];
            PanelMotion.Pop(elements.Icon, settings.PopSeconds, settings.PopOvershoot, delaySeconds);
        }

        /// <summary>The rank badge of a slot pops: it grows from nothing, past its size, and settles.</summary>
        public void PopRank(Slot slot, float popSeconds, float overshoot)
        {
            VisualElement badge = UnitIcons.RankBadge(slots[slot.BenchIndex].Rank);
            if (badge != null)
            {
                PanelMotion.Pop(badge, popSeconds, overshoot);
            }
        }

        /// <summary>The gear pip at <paramref name="index"/> of a slot pops.</summary>
        public void PopGearPip(Slot slot, int index, float popSeconds, float overshoot)
        {
            VisualElement pips = slots[slot.BenchIndex].Pips;
            if (index >= 0 && index < pips.childCount)
            {
                PanelMotion.Pop(pips[index], popSeconds, overshoot);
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
                OwnedUnit unit = party.State.Roster.Get(slot);
                SlotElements elements = slots[i];
                elements.Root.EnableInClassList(SELECTED_CLASS, selection.IsSelected(slot));
                elements.Root.EnableInClassList(EMPTY_CLASS, unit == null);
                RefreshTrainingTarget(i);
                ClassBand.Show(elements.Root, unit?.Entry.Class);

                if (unit == null)
                {
                    UnitIcons.ClearShape(elements.Icon);
                    UnitIcons.ShowRank(elements.Rank, 0);
                    GearPips.Clear(elements.Pips);
                    continue;
                }

                if (party.State.HasGear)
                {
                    GearPips.Show(elements.Pips, unit, party.State.Gear);
                }

                UnitAsset asset = party.Catalog.Get(unit.Entry.Id);
                UnitIcons.ShowShape(elements.Icon, asset.PortraitSprite, asset.IconTint(party.PlayerColor));
                UnitIcons.ShowRank(elements.Rank, unit.Rank);
            }
        }

        private readonly struct SlotElements
        {
            public SlotElements(VisualElement root)
            {
                Root = root;
                Icon = root.Q("slot-icon");
                Rank = root.Q("slot-rank");
                Pips = root.Q("slot-pips");
            }

            public VisualElement Root { get; }
            public VisualElement Icon { get; }
            public VisualElement Rank { get; }
            public VisualElement Pips { get; }
        }
    }
}
