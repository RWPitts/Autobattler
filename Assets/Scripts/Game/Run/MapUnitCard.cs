using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Decides which unit the map's unit card shows: the unit list row under the pointer (beside the row, unless it is the
    /// selected unit), else the selected unit, pinned in the card's own place with its Release button while the player may
    /// act. Promotions are not picked on the map, so the card never offers Promote. It changes no game state.
    /// </summary>
    public sealed class MapUnitCard
    {
        private readonly PartyContext party;
        private readonly UnitSelection selection;
        private readonly UnitInspector inspector;
        private Slot? hoveredRow;
        private Rect hoveredRowRect;

        public MapUnitCard(PartyContext party, UnitSelection selection, UnitInspector inspector)
        {
            this.party = party;
            this.selection = selection;
            this.inspector = inspector;
        }

        /// <summary>The pointer is over a unit list row (its unit's slot and the row's rect on the panel) or has left them all (null).</summary>
        public void SetHoveredRow(Slot? slot, Rect rowRect)
        {
            hoveredRow = slot;
            hoveredRowRect = rowRect;
            Refresh();
        }

        public void Refresh()
        {
            bool isBesideRow = false;
            InspectorSubject? shown = hoveredRow.HasValue ? Owned(hoveredRow.Value) : null;
            if (shown.HasValue)
            {
                isBesideRow = !selection.IsSelected(hoveredRow.Value);
            }
            else if (selection.HasSelection)
            {
                shown = Owned(selection.Slot);
            }

            inspector.Show(shown);
            inspector.PlaceBesideRow(isBesideRow ? hoveredRowRect : (Rect?)null);
        }

        /// <summary>Hides the card and forgets the hovered row.</summary>
        public void Hide()
        {
            hoveredRow = null;
            inspector.Show(null);
            inspector.PlaceBesideRow(null);
        }

        private InspectorSubject? Owned(Slot slot)
        {
            OwnedUnit owned = party.State.Roster.Get(slot);
            if (owned == null)
            {
                return null;
            }

            bool isSelected = selection.IsSelected(slot);
            return InspectorSubject.Owned(party.Catalog, owned, party.State.Classes, party.PlayerColor, isSelected && party.CanAct, false, party.State.Bonuses.HeartCost(owned.Rank), slot, "inspector.release_map");
        }
    }
}
