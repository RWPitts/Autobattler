using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>A short message that fades in over the screen and goes away by itself. The look is in Prep.uss.</summary>
    public sealed class Toast
    {
        private const string VISIBLE_CLASS = "toast--visible";

        private readonly Label label;
        private readonly long visibleMilliseconds;
        private IVisualElementScheduledItem pendingHide;

        public Toast(Label label, float visibleSeconds)
        {
            this.label = label;
            visibleMilliseconds = (long)(visibleSeconds * 1000f);
        }

        public void Show(string text)
        {
            label.text = text;
            label.AddToClassList(VISIBLE_CLASS);
            pendingHide?.Pause();
            pendingHide = label.schedule.Execute(Hide).StartingIn(visibleMilliseconds);
        }

        public void Hide()
        {
            pendingHide?.Pause();
            label.RemoveFromClassList(VISIBLE_CLASS);
        }
    }
}
