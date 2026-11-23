using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>The top bar of the map and its panels: the floor, the hearts (a heart icon with the number), and the gold.</summary>
    public sealed class RunTopBar
    {
        private readonly VisualElement bar;
        private readonly Label floorLabel;
        private readonly Label goldLabel;
        private readonly GoldCounterSettings goldSettings;
        private readonly HeartsView hearts;

        public RunTopBar(VisualElement root, GoldCounterSettings goldSettings, HeartsView hearts)
        {
            bar = root.Q("run-top-bar");
            floorLabel = bar.Q<Label>("floor-label");
            this.hearts = hearts;
            this.goldSettings = goldSettings;
            goldLabel = bar.Q<Label>("gold-label");
            Gold = new GoldCounter(goldLabel, goldSettings);
        }

        public GoldCounter Gold { get; private set; }

        /// <summary>Starts showing a run: its hearts and gold are set at once (no feedback for what an earlier run had).</summary>
        public void Bind(RunState run)
        {
            Gold = new GoldCounter(goldLabel, goldSettings);
            hearts.Show(run.Hearts);
            Refresh(run);
        }

        public void SetVisible(bool isVisible)
        {
            bar.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Shows the run's floor, hearts and gold. Hearts and gold change with their feedback after the first call.</summary>
        public void Refresh(RunState run)
        {
            floorLabel.text = run.Position.HasValue
                ? GameText.Format("map.floor_of", run.Position.Value.Floor, RunRules.BOSS_FLOOR)
                : GameText.Get("map.floor_start");
            hearts.Update(run.Hearts);
            Gold.Show(run.Prep.Gold);
        }
    }
}
