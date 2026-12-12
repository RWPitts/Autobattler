using System;
using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Decides which unit the inspector shows. During prep: the Recruit die under the pointer, else the unit list row
    /// under the pointer, else the board unit under the pointer (the player's or the enemy's), else a unit the player
    /// clicked, else the selected unit of their own. A hovered row's card is placed beside the row, unless that unit is
    /// the selected one.
    /// During a fight and its result: the unit the player clicked. Everything but the player's own selected unit is
    /// read-only. It only chooses what to show; it changes no game state.
    /// </summary>
    public sealed class InspectionController
    {
        private readonly BattleFlow loop;
        private readonly UnitSelection selection;
        private readonly BoardFocus focus;
        private readonly UnitInspector inspector;
        private readonly DiceTrayView diceTray;
        private int hoveredFace = -1;
        private Slot? hoveredRow;
        private Rect hoveredRowRect;
        private bool isBesideRow;
        private InspectorSubject? pinned;

        /// <summary>Raised whenever the inspector has been refreshed: what it shows may have changed.</summary>
        public event Action OnChanged;

        /// <summary>What the inspector shows right now, or null when it is hidden.</summary>
        public InspectorSubject? Shown { get; private set; }

        public InspectionController(BattleFlow loop, UnitSelection selection, BoardFocus focus, UnitInspector inspector, DiceTrayView dice)
        {
            this.loop = loop;
            this.selection = selection;
            this.focus = focus;
            this.inspector = inspector;
            diceTray = dice;
            dice.OnFaceHovered += SetHoveredFace;
        }

        /// <summary>The pointer is over a Recruit die (its index) or has left them all (-1).</summary>
        public void SetHoveredFace(int die)
        {
            hoveredFace = die;
            Refresh();
        }

        /// <summary>The pointer is over a unit list row (its unit's slot and the row's rect on the panel) or has left them all (null).</summary>
        public void SetHoveredRow(Slot? slot, Rect rowRect)
        {
            hoveredRow = slot;
            hoveredRowRect = rowRect;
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
            hoveredFace = -1;
            hoveredRow = null;
            pinned = null;
            Refresh();
        }

        public void Refresh()
        {
            isBesideRow = false;
            Shown = Current();
            inspector.Show(Shown);
            inspector.PlaceBesideRow(isBesideRow ? hoveredRowRect : (Rect?)null);
            OnChanged?.Invoke();
        }

        private InspectorSubject? Current()
        {
            if (loop.Phase != BattlePhase.Prep)
            {
                return pinned;
            }

            if (hoveredFace >= 0 && loop.State.Dice != null)
            {
                CatalogEntry face = diceTray.ShownCardAt(hoveredFace);
                if (face != null)
                {
                    int rank = loop.State.ClaimRankAt(hoveredFace);
                    UnitRoad road = UnitRoad.OfRecruit(loop.Catalog, face, rank, loop.State.Bonuses, loop.State.Classes);
                    return InspectorSubject.DiceFace(loop.Catalog.Get(face.Id), loop.PlayerColor, loop.State.Roster.OwnsClassMate(face), rank, loop.State.CopyTrainingXpAt(hoveredFace), road);
                }
            }

            if (hoveredRow.HasValue)
            {
                InspectorSubject? row = Owned(hoveredRow.Value);
                if (row.HasValue)
                {
                    isBesideRow = !selection.IsSelected(hoveredRow.Value);
                    return row;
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

        /// <summary>The unit standing on a board cell, the player's or the enemy's, or null when the cell is empty. The player's can only be released when it is also the selected one.</summary>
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
            if (owned == null)
            {
                return null;
            }

            bool isActing = isSelected && loop.Phase == BattlePhase.Prep;
            bool offersRetrain = isActing && loop.State.Bonuses.CanRetrain && owned.Branch != PickOption.None;
            PrepResult? retrain = offersRetrain ? loop.State.CheckRetrain(slot) : (PrepResult?)null;
            return InspectorSubject.Owned(loop.Catalog, owned, loop.State.Classes, loop.PlayerColor, isSelected, isActing, loop.ReleaseRefund(owned), slot, retrainCheck: retrain);
        }
    }
}
