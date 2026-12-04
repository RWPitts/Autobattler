using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Where the player's units can be pointed at during a drag (gear onto a unit): finds the unit under a panel point
    /// and marks it as the drop target. Prep has the unit list, the bench and the board (<see cref="PrepUnitTargets"/>);
    /// the map has the unit list and the bench.
    /// </summary>
    public interface IUnitTargets
    {
        /// <summary>Finds the player's unit under a panel point: its slot and where the thing pointed at (a list row, a bench slot, a board cell) is on the panel.</summary>
        bool TryGetUnitAt(Vector2 panelPoint, out Slot slot, out Rect rect);

        /// <summary>Whether a panel point is over the unit list: a drop there clears the selection, so the card leaves the list in view.</summary>
        bool IsOverList(Vector2 panelPoint);

        /// <summary>Marks the unit under a panel point as where the drag would land: green when allowed, red when not.</summary>
        void ShowDropTarget(Vector2 panelPoint, bool isAllowed);

        /// <summary>Takes every drop mark away.</summary>
        void ClearDropTargets();

        /// <summary>Called on every move of a drag, and with null when it ends, so the targets can make themselves seen (the unit card fades over the list).</summary>
        void FollowDrag(Vector2? panelPoint);
    }
}
