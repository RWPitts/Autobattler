using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>Fades one menu element in and out (and grows or shrinks it a little when it is a card). Hidden means <c>display: none</c>, so a hidden element never catches the pointer.</summary>
    public sealed class MenuFade
    {
        private readonly VisualElement element;
        private readonly MenuFeedbackSettings settings;
        private readonly bool scales;
        private IVisualElementScheduledItem tween;

        public MenuFade(VisualElement element, MenuFeedbackSettings settings, bool scales)
        {
            this.element = element;
            this.settings = settings;
            this.scales = scales;
        }

        public void Show()
        {
            Cancel();
            element.style.display = DisplayStyle.Flex;
            Apply(0f);
            tween = PanelTween.Run(element, settings.OpenSeconds, progress => Apply(Easing.OutCubic(progress)), Clear);
        }

        public void Hide()
        {
            Cancel();
            tween = PanelTween.Run(element, settings.CloseSeconds, progress => Apply(1f - Easing.InQuad(progress)), HideNow);
        }

        /// <summary>Hides at once, cancelling any fade.</summary>
        public void HideNow()
        {
            Cancel();
            element.style.display = DisplayStyle.None;
            Clear();
        }

        private void Cancel()
        {
            tween?.Pause();
            tween = null;
        }

        private void Apply(float amount)
        {
            element.style.opacity = amount;
            if (scales)
            {
                element.style.scale = new Scale(Vector3.one * Mathf.Lerp(settings.CardScale, 1f, amount));
            }
        }

        private void Clear()
        {
            element.style.opacity = StyleKeyword.Null;
            element.style.scale = StyleKeyword.Null;
        }
    }
}
