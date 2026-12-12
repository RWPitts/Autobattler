using System;
using Autobattler.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// Clicking a unit that is not the player's own shows it in the inspector, read-only: an enemy unit of the next
    /// fight during prep, or any unit of the fight on screen while it plays and after it ends. Any other click puts
    /// the inspector back. Pressing the player's own units is the <see cref="UnitDragger"/>'s job.
    /// </summary>
    public sealed class ClickInspector
    {
        private readonly VisualElement panelRoot;
        private readonly BattleFlow loop;
        private readonly BattlePlayback playback;
        private readonly BoardPicker board;
        private readonly UnitSelection selection;
        private readonly InspectionController inspection;
        private readonly Func<bool> isBlocked;

        /// <param name="panelRoot">The root of the whole panel. It is shared by every scene that uses the panel settings, so <see cref="Dispose"/> must take the callback off again.</param>
        /// <param name="isBlocked">True while a menu is open over the screen: a click then belongs to the menu, not to the board.</param>
        public ClickInspector(VisualElement panelRoot, BattleFlow loop, BattlePlayback playback, BoardPicker board, UnitSelection selection, InspectionController inspection, Func<bool> isBlocked)
        {
            this.panelRoot = panelRoot;
            this.loop = loop;
            this.playback = playback;
            this.board = board;
            this.selection = selection;
            this.inspection = inspection;
            this.isBlocked = isBlocked;
            panelRoot.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
        }

        public void Dispose()
        {
            panelRoot.UnregisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (evt.button != 0 || evt.target is Button || isBlocked())
            {
                return;
            }

            InspectorSubject subject;
            bool isPicked = loop.Phase == BattlePhase.Prep ? TryPickEnemy(evt.position, out subject) : TryPickFightUnit(evt.position, out subject);
            if (isPicked)
            {
                selection.Clear();
                inspection.Pin(subject);
            }
            else
            {
                inspection.Unpin();
            }
        }

        private bool TryPickEnemy(Vector2 panelPoint, out InspectorSubject subject)
        {
            if (board.TryGetEnemyCell(panelPoint, out Cell cell))
            {
                foreach (PlacementEntry placement in loop.Enemy.Placements)
                {
                    if (placement.Cell == cell)
                    {
                        subject = InspectorSubject.Enemy(placement.Unit, placement.Rank, loop.EnemyColor);
                        return true;
                    }
                }
            }

            subject = default;
            return false;
        }

        private bool TryPickFightUnit(Vector2 panelPoint, out InspectorSubject subject)
        {
            if (playback.TryPickUnit(board.PanelToWorld(panelPoint), out FightUnitInfo unit))
            {
                subject = InspectorSubject.FightUnit(unit.Definition, unit.Rank, unit.Sprite, unit.Color, unit.IsEnemy, unit.IsGrown);
                return true;
            }

            subject = default;
            return false;
        }
    }
}
