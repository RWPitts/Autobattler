using System.Collections.Generic;
using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The player's army as a strip of small slots (board units with a gold edge, then the bench), under the merchant's and
    /// the reward's cards, so it is clear what a unit would merge with and whether there is room. It is only a picture.
    /// </summary>
    public sealed class ArmyStrip
    {
        private const string SLOT_CLASS = "army-slot";
        private const string BOARD_CLASS = "army-slot--board";

        private readonly VisualElement strip;
        private readonly Label title;
        private readonly Dictionary<Slot, VisualElement> elements = new Dictionary<Slot, VisualElement>();

        public ArmyStrip(VisualElement strip, Label title)
        {
            this.strip = strip;
            this.title = title;
        }

        public void Show(PrepState state, UnitCatalogAsset catalog, Color tint)
        {
            strip.Clear();
            elements.Clear();
            int benchCount = 0;
            for (int row = 0; row < SimulationRules.ROWS_PER_TEAM; row++)
            {
                for (int column = 0; column < SimulationRules.COLUMNS; column++)
                {
                    AddSlot(Slot.Board(new Cell(column, row)), state, catalog, tint);
                }
            }

            for (int index = 0; index < RunRules.BENCH_SLOTS; index++)
            {
                if (AddSlot(Slot.Bench(index), state, catalog, tint))
                {
                    benchCount++;
                }
            }

            title.text = GameText.Format("army.title", state.Roster.BoardCount, state.Party.BoardSize, benchCount, RunRules.BENCH_SLOTS);
        }

        /// <summary>The strip's element for a slot, or null when the slot is empty.</summary>
        public VisualElement ElementOf(Slot slot)
        {
            return elements.TryGetValue(slot, out VisualElement element) ? element : null;
        }

        private bool AddSlot(Slot slot, PrepState state, UnitCatalogAsset catalog, Color tint)
        {
            OwnedUnit unit = state.Roster.Get(slot);
            if (unit == null)
            {
                return false;
            }

            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.AddToClassList(SLOT_CLASS);
            element.EnableInClassList(BOARD_CLASS, !slot.IsBench);

            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("slot-icon");
            UnitAsset asset = catalog.Get(unit.Entry.Id);
            UnitIcons.ShowShape(icon, asset.PortraitSprite, asset.IconTint(tint));
            element.Add(icon);

            var rank = new VisualElement { pickingMode = PickingMode.Ignore };
            rank.AddToClassList("rank-holder");
            UnitIcons.ShowRank(rank, unit.Rank);
            element.Add(rank);

            strip.Add(element);
            elements[slot] = element;
            return true;
        }
    }
}
