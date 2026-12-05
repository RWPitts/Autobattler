using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Where the party's units are drawn on the map, for the effects: a bench unit on its bench slot, a board unit on its
    /// unit list row. A release or a training redraws the list before its effect asks where the unit was, so the rows'
    /// places are remembered before each redraw.
    /// </summary>
    public sealed class MapUnitViews : IUnitViews
    {
        private readonly BenchView bench;
        private readonly UnitListView list;
        private readonly PlacementSettings settings;
        private readonly Dictionary<Slot, Rect> rowsBeforeRedraw = new Dictionary<Slot, Rect>();

        public MapUnitViews(BenchView bench, UnitListView list, PlacementSettings settings)
        {
            this.bench = bench;
            this.list = list;
            this.settings = settings;
        }

        /// <summary>Notes where every row is, just before the list is drawn again.</summary>
        public void RememberRows()
        {
            rowsBeforeRedraw.Clear();
            foreach (Slot slot in list.Slots)
            {
                rowsBeforeRedraw[slot] = list.RectOf(slot);
            }
        }

        public Rect RectOf(Slot slot)
        {
            if (slot.IsBench)
            {
                return bench.RectOf(slot);
            }

            return list.HasRow(slot) || !rowsBeforeRedraw.TryGetValue(slot, out Rect remembered) ? list.RectOf(slot) : remembered;
        }

        public void Squash(Slot slot)
        {
            if (slot.IsBench)
            {
                bench.Squash(slot);
            }
            else
            {
                list.Squash(slot, settings.SquashSeconds, settings.SquashAmount);
            }
        }

        public void PopGearPip(Slot slot, int index, float seconds, float overshoot)
        {
            if (slot.IsBench)
            {
                bench.PopGearPip(slot, index, seconds, overshoot);
            }
            else
            {
                list.PopGearBox(slot, index, seconds, overshoot);
            }
        }

        public void PopRank(Slot slot, float seconds, float overshoot)
        {
            if (slot.IsBench)
            {
                bench.PopRank(slot, seconds, overshoot);
            }
            else
            {
                list.PopRank(slot, seconds, overshoot);
            }
        }
    }
}
