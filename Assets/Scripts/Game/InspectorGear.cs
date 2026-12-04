using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The gear part of the unit card, for the player's own unit during prep: a row of its 1-3 slots (each worn piece's
    /// picture, which can be dragged out by <see cref="GearDragger"/>, or an empty frame) and, under the stats, one line
    /// per thing its gear does, greyed with the reason when it does nothing on this unit. The stat numbers stay the
    /// unit's own. Any other card shows no gear.
    /// </summary>
    public sealed class InspectorGear
    {
        private const string SLOT_CLASS = "gear-slot";
        private const string EMPTY_SLOT_CLASS = "gear-slot--empty";

        private readonly PartyContext party;
        private readonly GearPictures pictures;
        private readonly GearTooltip tooltip;
        private readonly VisualElement row;
        private readonly VisualElement lines;

        public InspectorGear(VisualElement documentRoot, PartyContext party, GearPictures pictures, GearTooltip tooltip)
        {
            this.party = party;
            this.pictures = pictures;
            this.tooltip = tooltip;
            row = documentRoot.Q("inspector-gear");
            lines = documentRoot.Q("inspector-gear-lines");
        }

        public void Show(InspectorSubject subject)
        {
            tooltip.Hide();
            row.Clear();
            lines.Clear();
            OwnedUnit unit = subject.GearSlot.HasValue && party.State.HasGear ? party.State.Roster.Get(subject.GearSlot.Value) : null;
            DisplayStyle display = unit != null ? DisplayStyle.Flex : DisplayStyle.None;
            row.style.display = display;
            lines.style.display = display;
            if (unit == null)
            {
                return;
            }

            for (int i = 0; i < unit.Slots; i++)
            {
                row.Add(SlotElement(subject, unit, i));
            }

            var allLines = new List<GearLine>();
            foreach (OwnedGear piece in unit.Gear)
            {
                GearCatalogEntry entry = party.State.Gear.Find(piece);
                if (entry != null)
                {
                    allLines.AddRange(GearText.Lines(entry.Piece, subject.Definition));
                }
            }

            GearLineList.Fill(lines, allLines);
            lines.style.display = allLines.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private VisualElement SlotElement(InspectorSubject subject, OwnedUnit unit, int index)
        {
            var slot = new VisualElement();
            slot.AddToClassList(SLOT_CLASS);
            if (index >= unit.Gear.Count)
            {
                slot.AddToClassList(EMPTY_SLOT_CLASS);
                return slot;
            }

            OwnedGear piece = unit.Gear[index];
            slot.userData = GearLocation.Worn(subject.GearSlot.Value, index);
            pictures.Show(slot, piece);
            tooltip.Attach(slot, piece, subject.Definition);
            return slot;
        }
    }
}
