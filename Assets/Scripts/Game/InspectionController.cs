using System;
using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Decides which unit the inspector shows. During prep: the shop card or Recruit die under the pointer, else the
    /// board unit under the pointer (the player's or the enemy's), else a unit the player clicked, else the selected
    /// unit of their own.
    /// During a fight and its result: the unit the player clicked. Everything but the player's own selected unit is
    /// read-only. It only chooses what to show; it changes no game state.
    /// </summary>
    public sealed class InspectionController
    {
        private readonly BattleFlow loop;
        private readonly UnitSelection selection;
        private readonly BoardFocus focus;
        private readonly UnitInspector inspector;
        private int hoveredCard = -1;
        private int hoveredFace = -1;
        private InspectorSubject? pinned;

        /// <summary>Raised whenever the inspector has been refreshed: what it shows may have changed.</summary>
        public event Action OnChanged;

        /// <summary>What the inspector shows right now, or null when it is hidden.</summary>
        public InspectorSubject? Shown { get; private set; }

        public InspectionController(BattleFlow loop, UnitSelection selection, BoardFocus focus, UnitInspector inspector, ShopView shop, DiceTrayView dice)
        {
            this.loop = loop;
            this.selection = selection;
            this.focus = focus;
            this.inspector = inspector;
            shop.OnCardHovered += SetHoveredCard;
            dice.OnFaceHovered += SetHoveredFace;
        }

        /// <summary>The pointer is over a shop card (its index) or has left them all (-1).</summary>
        public void SetHoveredCard(int cardIndex)
        {
            hoveredCard = cardIndex;
            Refresh();
        }

        /// <summary>The pointer is over a Recruit die (its index) or has left them all (-1).</summary>
        public void SetHoveredFace(int die)
        {
            hoveredFace = die;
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
            hoveredFace = -1;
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
            if (loop.Phase != BattlePhase.Prep)
            {
                return pinned;
            }

            if (hoveredCard >= 0 && loop.State.Shop != null)
            {
                CatalogEntry card = loop.State.Shop.CardAt(hoveredCard);
                if (card != null)
                {
                    return InspectorSubject.ShopCard(loop.Catalog.Get(card.Id), card, loop.PlayerColor, loop.State.Roster.OwnsClassMate(card), loop.State.Party.Level);
                }
            }

            if (hoveredFace >= 0 && loop.State.Dice != null)
            {
                CatalogEntry face = loop.State.Dice.CardAt(hoveredFace);
                if (face != null)
                {
                    return InspectorSubject.DiceFace(loop.Catalog.Get(face.Id), loop.PlayerColor, loop.State.Roster.OwnsClassMate(face), loop.State.Party.Level);
                }
            }

            if (focus.HoveredCell.HasValue)
            {
                InspectorSubject? hovered = UnitAt(focus.HoveredCell.Value);
                if (hovered.HasValue)
                {
                    return hovered;
                }
            }

            if (pinned.HasValue)
            {
                return pinned;
            }

            return selection.HasSelection ? Owned(selection.Slot) : null;
        }

        /// <summary>The unit standing on a board cell, the player's or the enemy's, or null when the cell is empty. The player's is only sellable when it is also the selected one.</summary>
        private InspectorSubject? UnitAt(Cell cell)
        {
            if (cell.Row < SimulationRules.ROWS_PER_TEAM)
            {
                return Owned(Slot.Board(cell));
            }

            foreach (PlacementEntry placement in loop.Enemy.Placements)
            {
                if (placement.Cell == cell)
                {
                    return InspectorSubject.Enemy(placement.Unit, placement.Rank, loop.EnemyColor);
                }
            }

            return null;
        }

        private InspectorSubject? Owned(Slot slot)
        {
            OwnedUnit owned = loop.State.Roster.Get(slot);
            bool isSelected = selection.HasSelection && selection.Slot.Equals(slot);
            return owned == null ? (InspectorSubject?)null : InspectorSubject.Owned(loop.Catalog.Get(owned.Entry.Id), owned, loop.PlayerColor, isSelected, isSelected && loop.IsRun, isSelected && loop.Phase == BattlePhase.Prep);
        }
    }
}
