using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>Runs a short animation on a UI element: a callback that gets progress from 0 to 1 over real seconds, on the element's own scheduler.</summary>
    public static class PanelTween
    {
        /// <param name="element">The element whose scheduler drives the animation (it stops if the element leaves the panel).</param>
        /// <param name="seconds">Real seconds the animation takes.</param>
        /// <param name="apply">Called every frame with progress from 0 to 1, and a last time with exactly 1.</param>
        /// <param name="onDone">Called once after the last <paramref name="apply"/>.</param>
        /// <param name="delaySeconds">Real seconds to wait before it starts.</param>
        /// <returns>The scheduled item: Pause it to cancel the animation (<paramref name="onDone"/> is then not called).</returns>
        public static IVisualElementScheduledItem Run(VisualElement element, float seconds, Action<float> apply, Action onDone = null, float delaySeconds = 0f)
        {
            float start = Time.realtimeSinceStartup + delaySeconds;
            float length = Mathf.Max(seconds, 0.0001f);
            IVisualElementScheduledItem item = null;
            item = element.schedule.Execute(() =>
            {
                float now = Time.realtimeSinceStartup;
                if (now < start)
                {
                    return;
                }

                float progress = Mathf.Clamp01((now - start) / length);
                apply(progress);
                if (progress >= 1f)
                {
                    item.Pause();
                    onDone?.Invoke();
                }
            }).Every(1);
            return item;
        }
    }
}
