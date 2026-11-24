using System.Collections.Generic;
using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// Shows the class counters on the board during prep. For the unit under the pointer, or else the one the
    /// inspector is showing (a selected unit, a clicked enemy, a shop card), the units on the other team it is strong
    /// against glow green and the ones it is weak against glow grey. It only shows the wheel and changes nothing.
    /// </summary>
    public sealed class CounterGlowView
    {
        private readonly BattleFlow loop;
        private readonly BoardPicker board;
        private readonly BoardFocus focus;
        private readonly InspectionController inspection;
        private readonly CounterGlowSettings settings;
        private readonly VisualElement layer;
        private readonly Dictionary<Cell, Glow> glows = new Dictionary<Cell, Glow>();

        public CounterGlowView(VisualElement root, BattleFlow loop, BoardPicker board, BoardFocus focus, InspectionController inspection, CounterGlowSettings settings)
        {
            this.loop = loop;
            this.board = board;
            this.focus = focus;
            this.inspection = inspection;
            this.settings = settings;
            layer = new VisualElement { pickingMode = PickingMode.Ignore };
            layer.style.position = Position.Absolute;
            layer.style.left = layer.style.top = layer.style.right = layer.style.bottom = 0f;
            root.Insert(root.IndexOf(root.Q("board-cursor")) + 1, layer);
        }

        /// <summary>Lights up the units the current focus is strong or weak against, and clears the rest.</summary>
        public void Refresh()
        {
            var wanted = new Dictionary<Cell, bool>();
            if (loop.Phase == BattlePhase.Prep && TryGetFocus(out bool isEnemy, out UnitClass focusClass) && ClassCounters.HasCounters(focusClass))
            {
                UnitClass strongVs = ClassCounters.StrongVs(focusClass);
                UnitClass weakVs = ClassCounters.WeakVs(focusClass);
                foreach ((Cell cell, UnitClass unitClass) in UnitsOfTeam(!isEnemy))
                {
                    if (unitClass == strongVs)
                    {
                        wanted[cell] = true;
                    }
                    else if (unitClass == weakVs)
                    {
                        wanted[cell] = false;
                    }
                }
            }

            RemoveGlowsNotIn(wanted);
            foreach (KeyValuePair<Cell, bool> entry in wanted)
            {
                Show(entry.Key, entry.Value);
            }
        }

        /// <summary>The unit the glow is about: the one under the pointer, else the one the inspector shows.</summary>
        private bool TryGetFocus(out bool isEnemy, out UnitClass unitClass)
        {
            if (focus.HoveredCell.HasValue && TryGetUnitAt(focus.HoveredCell.Value, out isEnemy, out unitClass))
            {
                return true;
            }

            InspectorSubject? shown = inspection.Shown;
            isEnemy = shown.HasValue && shown.Value.IsEnemy;
            unitClass = shown.HasValue ? (UnitClass)shown.Value.Definition.ClassId : default;
            return shown.HasValue;
        }

        private bool TryGetUnitAt(Cell cell, out bool isEnemy, out UnitClass unitClass)
        {
            isEnemy = cell.Row >= SimulationRules.ROWS_PER_TEAM;
            foreach ((Cell unitCell, UnitClass candidate) in UnitsOfTeam(isEnemy))
            {
                if (unitCell == cell)
                {
                    unitClass = candidate;
                    return true;
                }
            }

            unitClass = default;
            return false;
        }

        /// <summary>Every unit of one team on the prep board with its class: the enemy's next team, or the player's own units on the board.</summary>
        private IEnumerable<(Cell cell, UnitClass unitClass)> UnitsOfTeam(bool isEnemyTeam)
        {
            if (isEnemyTeam)
            {
                foreach (PlacementEntry placement in loop.Enemy.Placements)
                {
                    yield return (placement.Cell, placement.Unit.UnitClass);
                }

                yield break;
            }

            for (int row = 0; row < SimulationRules.ROWS_PER_TEAM; row++)
            {
                for (int column = 0; column < SimulationRules.COLUMNS; column++)
                {
                    var cell = new Cell(column, row);
                    OwnedUnit unit = loop.State.Roster.Get(Slot.Board(cell));
                    if (unit != null)
                    {
                        yield return (cell, unit.Entry.Class);
                    }
                }
            }
        }

        private void RemoveGlowsNotIn(Dictionary<Cell, bool> wanted)
        {
            var gone = new List<Cell>();
            foreach (KeyValuePair<Cell, Glow> entry in glows)
            {
                if (!wanted.ContainsKey(entry.Key))
                {
                    gone.Add(entry.Key);
                }
            }

            foreach (Cell cell in gone)
            {
                glows[cell].Element.RemoveFromHierarchy();
                glows.Remove(cell);
            }
        }

        private void Show(Cell cell, bool isStrong)
        {
            if (!glows.TryGetValue(cell, out Glow glow))
            {
                glow = new Glow(new VisualElement { pickingMode = PickingMode.Ignore }, isStrong);
                glow.Element.style.position = Position.Absolute;
                glow.Element.style.borderTopLeftRadius = glow.Element.style.borderTopRightRadius = glow.Element.style.borderBottomLeftRadius = glow.Element.style.borderBottomRightRadius = 8f;
                layer.Add(glow.Element);
                glows[cell] = glow;
                FadeIn(glow.Element);
            }
            else if (glow.IsStrong != isStrong)
            {
                glow = new Glow(glow.Element, isStrong);
                glows[cell] = glow;
            }

            Color color = isStrong ? settings.StrongColor : settings.WeakColor;
            VisualElement element = glow.Element;
            element.style.borderTopWidth = element.style.borderBottomWidth = element.style.borderLeftWidth = element.style.borderRightWidth = settings.OutlineWidth;
            Color outline = color;
            outline.a = settings.OutlineAlpha;
            element.style.borderTopColor = element.style.borderBottomColor = element.style.borderLeftColor = element.style.borderRightColor = outline;
            Color fill = color;
            fill.a = settings.FillAlpha;
            element.style.backgroundColor = fill;

            Rect rect = board.PanelRectOf(cell);
            element.style.left = rect.x;
            element.style.top = rect.y;
            element.style.width = rect.width;
            element.style.height = rect.height;
        }

        private void FadeIn(VisualElement element)
        {
            element.style.opacity = 0f;
            PanelTween.Run(element, settings.FadeInSeconds, progress => element.style.opacity = progress, () => element.style.opacity = StyleKeyword.Null);
        }

        private readonly struct Glow
        {
            public Glow(VisualElement element, bool isStrong)
            {
                Element = element;
                IsStrong = isStrong;
            }

            public VisualElement Element { get; }
            public bool IsStrong { get; }
        }
    }
}
