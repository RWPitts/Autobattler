using UnityEngine;

namespace Autobattler
{
    /// <summary>Easing curves for the prep screen's short effects. Every curve takes progress from 0 to 1.</summary>
    public static class Easing
    {
        /// <summary>Starts fast and settles: the way things arrive.</summary>
        public static float OutCubic(float progress)
        {
            float rest = 1f - Mathf.Clamp01(progress);
            return 1f - rest * rest * rest;
        }

        /// <summary>Starts slow and speeds up: the way things get pulled away.</summary>
        public static float InQuad(float progress)
        {
            float clamped = Mathf.Clamp01(progress);
            return clamped * clamped;
        }

        /// <summary>
        /// A pop: 0 rising past 1 to <paramref name="overshoot"/> at 60 percent of the time, then settling on 1.
        /// With an overshoot of 1.1 a thing grows to 110 percent and eases back to its size.
        /// </summary>
        public static float Pop(float progress, float overshoot)
        {
            const float PEAK_AT = 0.6f;
            float clamped = Mathf.Clamp01(progress);
            if (clamped < PEAK_AT)
            {
                return overshoot * OutCubic(clamped / PEAK_AT);
            }

            float settle = (clamped - PEAK_AT) / (1f - PEAK_AT);
            return Mathf.Lerp(overshoot, 1f, settle * settle * (3f - 2f * settle));
        }
    }
}
