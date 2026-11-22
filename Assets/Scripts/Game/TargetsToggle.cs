using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>The "Show targets" button of the prep screen: switches the lines from every unit to its first target on and off.</summary>
    public sealed class TargetsToggle
    {
        private const string ON_CLASS = "targets-button--on";

        private readonly Button button;
        private readonly BoardFocus focus;

        public TargetsToggle(VisualElement root, BoardFocus focus)
        {
            this.focus = focus;
            button = root.Q<Button>("targets-button");
            button.clicked += () => focus.SetShowAllTargets(!focus.ShowAllTargets);
            focus.OnChanged += Refresh;
            Refresh();
        }

        private void Refresh()
        {
            button.text = GameText.Format("targets.button", GameText.Get(focus.ShowAllTargets ? "toggle.on" : "toggle.off"));
            button.EnableInClassList(ON_CLASS, focus.ShowAllTargets);
        }
    }
}
