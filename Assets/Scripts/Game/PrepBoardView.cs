using System;
using System.Collections;
using System.Collections.Generic;
using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Draws the board while the player preps: their own units on rows 0 to 2 and the enemy team they will fight next
    /// on rows 3 to 5. It redraws whenever the prep state changes, and is hidden while a fight is on screen.
    /// </summary>
    public sealed class PrepBoardView : MonoBehaviour
    {
        [SerializeField, Tooltip("The practice loop whose prep state and enemy team are drawn.")]
        private BattleFlow loop;

        [SerializeField, Tooltip("The prefab spawned for every unit.")]
        private UnitView unitPrefab;

        [SerializeField, Tooltip("Parent object for the spawned units. It is switched off while a fight is on screen.")]
        private Transform unitsRoot;

        private readonly Dictionary<Cell, UnitView> ownViews = new Dictionary<Cell, UnitView>();
        private readonly Dictionary<Cell, UnitView> unitViews = new Dictionary<Cell, UnitView>();
        private Cell? hoveredCell;

        public void SetHoveredCell(Cell? cell)
        {
            if (hoveredCell.HasValue && unitViews.TryGetValue(hoveredCell.Value, out UnitView previous))
            {
                previous.SetBarsHovered(false);
            }

            hoveredCell = cell;
            if (cell.HasValue && unitViews.TryGetValue(cell.Value, out UnitView hovered))
            {
                hovered.SetBarsHovered(true);
            }
        }

        /// <summary>Hides the player's unit on a cell, as the one being dragged. <see cref="ShowAllUnits"/> brings it back.</summary>
        public void HideUnitAt(Cell cell)
        {
            if (ownViews.TryGetValue(cell, out UnitView view))
            {
                view.gameObject.SetActive(false);
            }
        }

        public void ShowAllUnits()
        {
            foreach (UnitView view in ownViews.Values)
            {
                view.gameObject.SetActive(true);
            }
        }

        /// <summary>Hides or shows the player's unit on a cell, so an effect can bring it in later.</summary>
        public void SetHeld(Cell cell, bool isHeld)
        {
            if (ownViews.TryGetValue(cell, out UnitView view))
            {
                view.gameObject.SetActive(!isHeld);
            }
        }

        /// <summary>The unit on a cell grows from nothing, a little past its size, and settles. It stays hidden until the delay is over.</summary>
        public void PopUnit(Cell cell, float seconds, float overshoot, float delaySeconds = 0f)
        {
            if (ownViews.TryGetValue(cell, out UnitView view))
            {
                StartCoroutine(AnimateScale(view.transform, seconds, delaySeconds, false, progress => Vector2.one * Easing.Pop(progress, overshoot)));
            }
        }

        /// <summary>The unit on a cell squashes wider and shorter, pressed down on its bottom edge, as if it had just landed.</summary>
        public void SquashUnit(Cell cell, float seconds, float amount)
        {
            if (ownViews.TryGetValue(cell, out UnitView view))
            {
                StartCoroutine(AnimateScale(view.transform, seconds, 0f, true, progress =>
                {
                    float arc = Mathf.Sin(progress * Mathf.PI) * amount;
                    return new Vector2(1f + arc, 1f - arc);
                }));
            }
        }

        /// <summary>The rank badge of the unit on a cell pops.</summary>
        public void PopRank(Cell cell, float seconds, float overshoot)
        {
            if (ownViews.TryGetValue(cell, out UnitView view))
            {
                view.PopRank(seconds, overshoot);
            }
        }

        /// <summary>The gear pip at <paramref name="index"/> of the unit on a cell pops.</summary>
        public void PopGearPip(Cell cell, int index, float seconds, float overshoot)
        {
            if (ownViews.TryGetValue(cell, out UnitView view))
            {
                view.PopGearPip(index, seconds, overshoot);
            }
        }

        private static IEnumerator AnimateScale(Transform target, float seconds, float delaySeconds, bool anchorBottom, Func<float, Vector2> scaleAt)
        {
            Vector3 restPosition = target.position;
            float start = Time.unscaledTime + delaySeconds;
            ApplyScale(target, restPosition, scaleAt(0f), anchorBottom);
            while (target != null)
            {
                float progress = Mathf.Clamp01((Time.unscaledTime - start) / Mathf.Max(seconds, 0.0001f));
                ApplyScale(target, restPosition, scaleAt(progress), anchorBottom);
                if (progress >= 1f)
                {
                    break;
                }

                yield return null;
            }

            if (target != null)
            {
                target.localScale = Vector3.one;
                target.position = restPosition;
            }
        }

        private static void ApplyScale(Transform target, Vector3 restPosition, Vector2 scale, bool anchorBottom)
        {
            target.localScale = new Vector3(scale.x, scale.y, 1f);
            target.position = anchorBottom ? restPosition + Vector3.down * ((1f - scale.y) * 0.5f * BoardLayout.UNIT_SIZE) : restPosition;
        }

        private PrepState state;

        private void Start()
        {
            state = loop.State;
            state.OnChanged += Rebuild;
            loop.OnPhaseChanged += HandlePhaseChanged;
            Rebuild();
        }

        private void OnDestroy()
        {
            // A run's prep state outlives this scene, so it must always be let go of, even when the flow is already gone.
            if (state != null)
            {
                state.OnChanged -= Rebuild;
            }

            if (loop != null)
            {
                loop.OnPhaseChanged -= HandlePhaseChanged;
            }
        }

        private void HandlePhaseChanged()
        {
            bool isPrep = loop.Phase == BattlePhase.Prep;
            unitsRoot.gameObject.SetActive(isPrep);
            if (isPrep)
            {
                Rebuild();
            }
        }

        private void Rebuild()
        {
            if (loop.Phase != BattlePhase.Prep)
            {
                return;
            }

            Cell? cellToRehover = hoveredCell;

            for (int i = unitsRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(unitsRoot.GetChild(i).gameObject);
            }

            ownViews.Clear();
            unitViews.Clear();
            SpawnOwnUnits();
            foreach (PlacementEntry placement in loop.Enemy.Placements)
            {
                Spawn(placement.Unit, placement.Rank, placement.Cell, loop.EnemyColor, true);
            }

            hoveredCell = null;
            SetHoveredCell(cellToRehover);
        }

        private void SpawnOwnUnits()
        {
            for (int row = 0; row < SimulationRules.ROWS_PER_TEAM; row++)
            {
                for (int column = 0; column < SimulationRules.COLUMNS; column++)
                {
                    var cell = new Cell(column, row);
                    OwnedUnit unit = loop.State.Roster.Get(Slot.Board(cell));
                    if (unit != null)
                    {
                        ownViews[cell] = Spawn(loop.Catalog.Get(unit.Entry.Id), unit.Rank, cell, loop.PlayerColor, branch: unit.Branch);
                        if (loop.State.HasGear)
                        {
                            ownViews[cell].ShowGearPips(unit.Slots, GearPips.WornKinds(unit, loop.State.Gear));
                        }
                    }
                }
            }
        }

        private UnitView Spawn(UnitAsset unit, int rank, Cell cell, Color color, bool facesLeft = false, PromotionBranch branch = PromotionBranch.None)
        {
            UnitView view = Instantiate(unitPrefab, BoardLayout.CellToWorld(cell), Quaternion.identity, unitsRoot);
            view.name = unit.NameKey + " " + cell.Column + "," + cell.Row;
            UnitDefinition definition = unit.ToDefinition();
            int maxMana = definition.Ability != null ? definition.MaxMana : 0;
            view.Initialize(unit.BodySprite, color, rank, SimulationRules.ScaleByRank(definition.MaxHp, rank), maxMana, unit.CharacterFor(branch), facesLeft, unit.PortraitSprite);
            view.Advance(0f);
            unitViews[cell] = view;
            return view;
        }
    }
}
