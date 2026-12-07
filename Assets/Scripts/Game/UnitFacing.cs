using UnityEngine;

namespace Autobattler
{
    /// <summary>Which way a unit faces on the board: +1 is right, -1 is left.</summary>
    public static class UnitFacing
    {
        /// <summary>A point less than this far to the side, in world units, is straight above or below the unit: it keeps its facing.</summary>
        public const float SIDEWAYS_DEAD_ZONE = BoardLayout.CELL_WIDTH * 0.25f;

        /// <summary>The facing that looks from <paramref name="fromX"/> toward <paramref name="toX"/>, or <paramref name="current"/> when the point is straight above or below.</summary>
        public static float Toward(float fromX, float toX, float current)
        {
            float sideways = toX - fromX;
            return Mathf.Abs(sideways) < SIDEWAYS_DEAD_ZONE ? current : Mathf.Sign(sideways);
        }
    }
}
