using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>The small motions the prep screen plays on one UI element: pop, squash, pulse and shake. Each puts the element back exactly as it was when it ends.</summary>
    public static class PanelMotion
    {
        /// <summary>Fades an earned reward in as it rises into its resting position.</summary>
        public static void RiseIn(VisualElement element, float seconds, float pixels, float delaySeconds = 0f)
        {
            element.style.opacity = 0f;
            element.style.translate = new Translate(0f, pixels);
            PanelTween.Run(
                element,
                seconds,
                progress =>
                {
                    float eased = Easing.OutCubic(progress);
                    element.style.opacity = eased;
                    element.style.translate = new Translate(0f, pixels * (1f - eased));
                },
                () =>
                {
                    element.style.opacity = StyleKeyword.Null;
                    element.style.translate = StyleKeyword.Null;
                },
                delaySeconds);
        }

        /// <summary>Grows from nothing to <paramref name="overshoot"/> times its size and settles on full size. It stays invisible until <paramref name="delaySeconds"/> have passed.</summary>
        public static void Pop(VisualElement element, float seconds, float overshoot, float delaySeconds = 0f)
        {
            element.style.scale = new Scale(Vector3.zero);
            PanelTween.Run(
                element,
                seconds,
                progress => element.style.scale = new Scale(Vector3.one * Easing.Pop(progress, overshoot)),
                () => element.style.scale = StyleKeyword.Null,
                delaySeconds);
        }

        /// <summary>Squashes wider and shorter by <paramref name="amount"/> (0.2 is 20 percent) pressed down on its bottom edge, and springs back.</summary>
        public static void Squash(VisualElement element, float seconds, float amount)
        {
            element.style.transformOrigin = new TransformOrigin(Length.Percent(50f), Length.Percent(100f));
            PanelTween.Run(
                element,
                seconds,
                progress =>
                {
                    float arc = Mathf.Sin(progress * Mathf.PI) * amount;
                    element.style.scale = new Scale(new Vector3(1f + arc, 1f - arc, 1f));
                },
                () =>
                {
                    element.style.scale = StyleKeyword.Null;
                    element.style.transformOrigin = StyleKeyword.Null;
                });
        }

        /// <summary>Swells to <paramref name="scale"/> times its size and back, after <paramref name="delaySeconds"/>.</summary>
        public static void Pulse(VisualElement element, float seconds, float scale, float delaySeconds = 0f)
        {
            PanelTween.Run(
                element,
                seconds,
                progress => element.style.scale = new Scale(Vector3.one * Mathf.Lerp(1f, scale, Mathf.Sin(progress * Mathf.PI))),
                () => element.style.scale = StyleKeyword.Null,
                delaySeconds);
        }

        /// <summary>Turns over like a card: folded edge-on (no width) until <paramref name="delaySeconds"/> have passed, then opens to full width.</summary>
        public static void Flip(VisualElement element, float seconds, float delaySeconds = 0f)
        {
            element.style.scale = new Scale(new Vector3(0f, 1f, 1f));
            PanelTween.Run(
                element,
                seconds,
                progress => element.style.scale = new Scale(new Vector3(Easing.OutCubic(progress), 1f, 1f)),
                () => element.style.scale = StyleKeyword.Null,
                delaySeconds);
        }

        /// <summary>Wobbles sideways by up to <paramref name="pixels"/>, dying away: "no".</summary>
        public static void Shake(VisualElement element, float seconds, float pixels)
        {
            const float WOBBLES = 3f;
            PanelTween.Run(
                element,
                seconds,
                progress => element.style.translate = new Translate(Mathf.Sin(progress * WOBBLES * 2f * Mathf.PI) * pixels * (1f - progress), 0f),
                () => element.style.translate = StyleKeyword.Null);
        }
    }
}
