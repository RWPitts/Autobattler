using System;
using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Decides which unit the inspector shows. During prep: the shop card under the pointer, else an enemy unit the
    /// player clicked, else the selected unit of their own. During a fight and its result: the unit the player clicked.
    /// Everything but the player's own unit is read-only. It only chooses what to show; it changes no game state.
    /// </summary>
    public sealed class InspectionController
    {
        private readonly PracticeLoop loop;
        private readonly UnitSelection selection;
        private readonly UnitInspector inspector;
        private int hoveredCard = -1;
        private InspectorSubject? pinned;

        /// <summary>Raised whenever the inspector has been refreshed: what it shows may have changed.</summary>
        public event Action OnChanged;

        /// <summary>What the inspector shows right now, or null when it is hidden.</summary>
        public InspectorSubject? Shown { get; private set; }

        public InspectionController(PracticeLoop loop, UnitSelection selection, UnitInspector inspector, ShopView shop)
        {
            this.loop = loop;
            this.selection = selection;
            this.inspector = inspector;
            shop.OnCardHovered += SetHoveredCard;
        }

        /// <summary>The pointer is over a shop card (its index) or has left them all (-1).</summary>
        public void SetHoveredCard(int cardIndex)
        {
            hoveredCard = cardIndex;
            Refresh();
        }

        /// <summary>Keeps showing this unit (a clicked enemy or fight unit) until something else is clicked.</summary>
        public void Pin(InspectorSubject subject)
        {
            pinned = subject;
            Refresh();
        }

        public void Unpin()
        {
            if (!pinned.HasValue)
            {
                return;
            }

            pinned = null;
            Refresh();
        }

        /// <summary>The phase changed: nothing carries over from one phase to the next.</summary>
        public void Reset()
        {
            hoveredCard = -1;
            pinned = null;
            Refresh();
        }

        public void Refresh()
        {
            Shown = Current();
            inspector.Show(Shown);
            OnChanged?.Invoke();
        }

        private InspectorSubject? Current()
        {
            if (loop.Phase != PracticePhase.Prep)
            {
                return pinned;
            }

            if (hoveredCard >= 0)
            {
                CatalogEntry card = loop.State.Shop.CardAt(hoveredCard);
                if (card != null)
                {
                    return InspectorSubject.ShopCard(loop.Catalog.Get(card.Id), card, loop.PlayerColor, loop.State.MergeStarIfBought(hoveredCard));
                }
            }

            if (pinned.HasValue)
            {
                return pinned;
            }

            OwnedUnit owned = selection.HasSelection ? loop.State.Roster.Get(selection.Slot) : null;
            return owned == null ? (InspectorSubject?)null : InspectorSubject.Owned(loop.Catalog.Get(owned.Entry.Id), owned, loop.PlayerColor);
        }
    }
}
