using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// How one shot of the <see cref="ProjectileLauncher"/> looks: a bow unit's own arrow, drawn untinted at the
    /// character's scale and pointing along its flight, or else the plain dot in the team colour.
    /// </summary>
    public readonly struct ShotLook
    {
        private ShotLook(Sprite sprite, Color color, Vector3 scale, bool pointsAlongFlight)
        {
            Sprite = sprite;
            Color = color;
            Scale = scale;
            PointsAlongFlight = pointsAlongFlight;
        }

        public Sprite Sprite { get; }
        public Color Color { get; }

        /// <summary>The shot's size in world units.</summary>
        public Vector3 Scale { get; }

        public bool PointsAlongFlight { get; }

        /// <param name="ownSprite">The shooter's own shot (its arrow), or null.</param>
        /// <param name="ownScale">The world scale of the shooter's own shot.</param>
        public static ShotLook For(Sprite ownSprite, Vector3 ownScale, Color teamColor, Sprite dotSprite, float dotSize)
        {
            return ownSprite != null
                ? new ShotLook(ownSprite, Color.white, ownScale, true)
                : new ShotLook(dotSprite, teamColor, new Vector3(dotSize, dotSize, 1f), false);
        }

        /// <summary>
        /// The turn that points a sprite drawn facing right along the flight from <paramref name="from"/> to
        /// <paramref name="to"/>. A leftward shot is also flipped upside down, so it is not drawn belly-up.
        /// </summary>
        public static Quaternion RotationAlong(Vector3 from, Vector3 to, out bool flipY)
        {
            Vector2 direction = to - from;
            flipY = direction.x < 0f;
            if (direction.sqrMagnitude <= 0f)
            {
                return Quaternion.identity;
            }

            return Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }
    }
}
