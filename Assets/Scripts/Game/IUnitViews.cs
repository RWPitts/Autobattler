using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Where the player's units are drawn and their small motions, for the effects of training and gear. Prep has the
    /// bench and the board (<see cref="SlotViews"/>); the map has the bench and the unit list.
    /// </summary>
    public interface IUnitViews
    {
        /// <summary>Where a slot's unit is on the panel.</summary>
        Rect RectOf(Slot slot);

        /// <summary>The unit in a slot squashes as if it had just landed.</summary>
        void Squash(Slot slot);

        /// <summary>The gear pip at <paramref name="index"/> of the unit in a slot pops.</summary>
        void PopGearPip(Slot slot, int index, float seconds, float overshoot);

        /// <summary>The unit's rank badge pops.</summary>
        void PopRank(Slot slot, float seconds, float overshoot);
    }
}
