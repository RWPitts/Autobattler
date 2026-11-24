using UnityEngine;

namespace Autobattler
{
    /// <summary>The flipbook arithmetic, away from Unity objects: which frame a time shows, and which way a picture faces.</summary>
    public static class EffectTiming
    {
        /// <summary>Returned by <see cref="FrameAt"/> once a one-shot effect has shown its last frame.</summary>
        public const int FINISHED = -1;

        /// <summary>The frame shown <paramref name="elapsed"/> seconds after the start, or <see cref="FINISHED"/>. A looping effect never finishes; time before the start shows the first frame.</summary>
        public static int FrameAt(float elapsed, float framesPerSecond, int frameCount, bool loop)
        {
            int frame = Mathf.Max(0, Mathf.FloorToInt(elapsed * framesPerSecond));
            if (loop)
            {
                return frame % frameCount;
            }

            return frame >= frameCount ? FINISHED : frame;
        }

        /// <summary>Whether to mirror a picture and how far to tilt it (degrees, counter-clockwise) for an action from <paramref name="source"/> to <paramref name="place"/>.</summary>
        public static void Face(EffectFacing facing, Vector2 source, Vector2 place, out bool mirror, out float degrees)
        {
            mirror = false;
            degrees = 0f;
            Vector2 way = place - source;
            if (facing == EffectFacing.None || way.sqrMagnitude < 0.0001f)
            {
                return;
            }

            mirror = way.x < -0.0001f;
            if (facing == EffectFacing.AimAtTarget)
            {
                float tilt = Mathf.Atan2(way.y, Mathf.Abs(way.x)) * Mathf.Rad2Deg;
                degrees = mirror ? -tilt : tilt;
            }
        }
    }
}
