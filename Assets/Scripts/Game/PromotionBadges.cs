using System.Collections.Generic;
using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The pulsing star on every unit that may pick its promotion branch: on the bench it is each slot's slot-promote
    /// element, on the board a badge made here and placed over the unit's cell in the promotion-badges layer.
    /// </summary>
    public sealed class PromotionBadges
    {
        private const string BADGE_CLASS = "promotion-badge";
        /// <summary>The swollen half of the star's pulse; the unit list pulses its stars with it too.</summary>
        public const string PULSE_CLASS = "promotion-badge--pulse";
        private const float BADGE_INSET = 4f;

        private readonly BattleFlow loop;
        private readonly BoardPicker board;
        private readonly VisualElement layer;
        private readonly VisualElement[] benchBadges = new VisualElement[RunRules.BENCH_SLOTS];
        private readonly List<VisualElement> boardBadges = new List<VisualElement>();
        private bool pulsing;

        public PromotionBadges(VisualElement root, BattleFlow loop, BoardPicker board, float pulseSeconds)
        {
            this.loop = loop;
            this.board = board;
            layer = root.Q("promotion-badges");
            for (int i = 0; i < RunRules.BENCH_SLOTS; i++)
            {
                benchBadges[i] = root.Q("bench-slot-" + i).Q("slot-promote");
            }

            layer.schedule.Execute(TogglePulse).Every((long)(pulseSeconds * 1000f));
        }

        /// <summary>Shows a badge on each unit that may promote, and hides the rest.</summary>
        public void Refresh()
        {
            Roster roster = loop.State.Roster;
            for (int i = 0; i < RunRules.BENCH_SLOTS; i++)
            {
                bool canPromote = roster.Get(Slot.Bench(i))?.CanPromote == true;
                benchBadges[i].style.display = canPromote ? DisplayStyle.Flex : DisplayStyle.None;
            }

            int shown = 0;
            for (int row = 0; row < SimulationRules.ROWS; row++)
            {
                for (int column = 0; column < SimulationRules.COLUMNS; column++)
                {
                    var cell = new Cell(column, row);
                    if (roster.Get(Slot.Board(cell))?.CanPromote == true)
                    {
                        Place(BoardBadge(shown++), board.PanelRectOf(cell));
                    }
                }
            }

            for (int i = shown; i < boardBadges.Count; i++)
            {
                boardBadges[i].style.display = DisplayStyle.None;
            }
        }

        private VisualElement BoardBadge(int index)
        {
            if (index == boardBadges.Count)
            {
                var badge = new VisualElement { pickingMode = PickingMode.Ignore };
                badge.AddToClassList(BADGE_CLASS);
                badge.EnableInClassList(PULSE_CLASS, pulsing);
                layer.Add(badge);
                boardBadges.Add(badge);
            }

            return boardBadges[index];
        }

        private static void Place(VisualElement badge, Rect cellRect)
        {
            badge.style.left = cellRect.x + BADGE_INSET;
            badge.style.top = cellRect.y + BADGE_INSET;
            badge.style.display = DisplayStyle.Flex;
        }

        private void TogglePulse()
        {
            pulsing = !pulsing;
            foreach (VisualElement badge in benchBadges)
            {
                badge.EnableInClassList(PULSE_CLASS, pulsing);
            }

            foreach (VisualElement badge in boardBadges)
            {
                badge.EnableInClassList(PULSE_CLASS, pulsing);
            }
        }
    }
}
