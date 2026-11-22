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
        private PracticeLoop loop;

        [SerializeField, Tooltip("The prefab spawned for every unit.")]
        private UnitView unitPrefab;

        [SerializeField, Tooltip("Parent object for the spawned units. It is switched off while a fight is on screen.")]
        private Transform unitsRoot;

        private readonly Dictionary<Cell, UnitView> ownViews = new Dictionary<Cell, UnitView>();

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

        private void Start()
        {
            loop.State.OnChanged += Rebuild;
            loop.OnPhaseChanged += HandlePhaseChanged;
            Rebuild();
        }

        private void OnDestroy()
        {
            if (loop == null)
            {
                return;
            }

            loop.OnPhaseChanged -= HandlePhaseChanged;
            if (loop.State != null)
            {
                loop.State.OnChanged -= Rebuild;
            }
        }

        private void HandlePhaseChanged()
        {
            bool isPrep = loop.Phase == PracticePhase.Prep;
            unitsRoot.gameObject.SetActive(isPrep);
            if (isPrep)
            {
                Rebuild();
            }
        }

        private void Rebuild()
        {
            if (loop.Phase != PracticePhase.Prep)
            {
                return;
            }

            for (int i = unitsRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(unitsRoot.GetChild(i).gameObject);
            }

            ownViews.Clear();
            SpawnOwnUnits();
            foreach (PlacementEntry placement in loop.Enemy.Placements)
            {
                Spawn(placement.Unit, placement.StarLevel, placement.Cell, loop.EnemyColor);
            }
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
                        ownViews[cell] = Spawn(loop.Catalog.Get(unit.Entry.Id), unit.StarLevel, cell, loop.PlayerColor);
                    }
                }
            }
        }

        private UnitView Spawn(UnitAsset unit, int starLevel, Cell cell, Color color)
        {
            UnitView view = Instantiate(unitPrefab, BoardLayout.CellToWorld(cell), Quaternion.identity, unitsRoot);
            view.name = unit.NameKey + " " + cell.Column + "," + cell.Row;
            UnitDefinition definition = unit.ToDefinition();
            int maxMana = definition.Ability != null ? definition.MaxMana : 0;
            view.Initialize(unit.BodySprite, color, starLevel, SimulationRules.ScaleByStars(definition.MaxHp, starLevel), maxMana);
            view.Advance(0f);
            return view;
        }
    }
}
