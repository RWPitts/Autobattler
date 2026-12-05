using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>The player's units on the map as drag targets: a unit list row first, then a bench slot. The map has no board.</summary>
    public sealed class MapUnitTargets : IUnitTargets
    {
        private readonly PartyContext party;
        private readonly UnitListView list;
        private readonly BenchView bench;

        public MapUnitTargets(PartyContext party, UnitListView list, BenchView bench)
        {
            this.party = party;
            this.list = list;
            this.bench = bench;
        }

        public bool TryGetUnitAt(Vector2 panelPoint, out Slot slot, out Rect rect)
        {
            if (list.TryGetRow(panelPoint, out slot))
            {
                rect = list.RectOf(slot);
                return true;
            }

            if (!bench.TryGetSlot(panelPoint, out slot))
            {
                rect = default;
                return false;
            }

            rect = bench.RectOf(slot);
            return party.State.Roster.Get(slot) != null;
        }

        public bool IsOverList(Vector2 panelPoint)
        {
            return list.Contains(panelPoint);
        }

        public void ShowDropTarget(Vector2 panelPoint, bool isAllowed)
        {
            if (list.TryGetRow(panelPoint, out Slot row))
            {
                list.ShowDropTarget(row, isAllowed);
            }
            else if (bench.TryGetSlot(panelPoint, out Slot benchSlot))
            {
                bench.ShowDropTarget(benchSlot, isAllowed);
            }
        }

        public void ClearDropTargets()
        {
            list.ShowDropTarget(null);
            bench.ShowDropTarget(null);
        }

        public void FollowDrag(Vector2? panelPoint)
        {
            list.FollowDrag(panelPoint);
        }
    }
}
