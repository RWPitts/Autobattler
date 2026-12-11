using System;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// One hand-placed way for the 3 Recruit dice to lie on the tray's felt: the centre of each die, in pixels from the
    /// felt's top-left corner. The spots never overlap, even after the small random offset and tilt of a throw.
    /// </summary>
    [Serializable]
    public sealed class DiceRestPattern
    {
        [SerializeField, Tooltip("Centre of the first die, in pixels from the felt's top-left corner.")]
        private Vector2 firstDie;

        [SerializeField, Tooltip("Centre of the second die, in pixels from the felt's top-left corner.")]
        private Vector2 secondDie;

        [SerializeField, Tooltip("Centre of the third die, in pixels from the felt's top-left corner.")]
        private Vector2 thirdDie;

        public DiceRestPattern(Vector2 firstDie, Vector2 secondDie, Vector2 thirdDie)
        {
            this.firstDie = firstDie;
            this.secondDie = secondDie;
            this.thirdDie = thirdDie;
        }

        /// <summary>The centre of a die (0 to 2) on the felt.</summary>
        public Vector2 SpotOf(int die)
        {
            return die == 0 ? firstDie : die == 1 ? secondDie : thirdDie;
        }

        /// <summary>The 4 patterns of a 552 x 424 felt for 140 px dice: a V, an upturned V, a diagonal and a zigzag.</summary>
        public static DiceRestPattern[] Defaults()
        {
            return new[]
            {
                new DiceRestPattern(new Vector2(100f, 108f), new Vector2(278f, 322f), new Vector2(456f, 108f)),
                new DiceRestPattern(new Vector2(104f, 318f), new Vector2(276f, 104f), new Vector2(452f, 316f)),
                new DiceRestPattern(new Vector2(96f, 100f), new Vector2(278f, 212f), new Vector2(460f, 324f)),
                new DiceRestPattern(new Vector2(96f, 110f), new Vector2(250f, 320f), new Vector2(458f, 180f)),
            };
        }
    }
}
