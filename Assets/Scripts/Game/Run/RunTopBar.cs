using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>The top bar of the map and its panels: the stops to the boss, the hearts (a heart icon with the number), the gold, and the leader and boons.</summary>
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
            Picks = new RunPicksBar(bar.Q("run-picks"), root.Q("picks-hover"));
        }

        public GoldCounter Gold { get; private set; }

        /// <summary>The leader portrait and the boon icons.</summary>
        public RunPicksBar Picks { get; }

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
            Picks.SetVisible(isVisible);
        }

        /// <summary>Shows the stops to the boss, the hearts, the gold, the leader and the boons. Hearts and gold change with their feedback after the first call.</summary>
        public void Refresh(RunState run)
        {
            floorLabel.text = StopsToBoss.Text(run.Position.HasValue ? run.Position.Value.Floor : 0);
            hearts.Update(run.Hearts);
            Gold.Show(run.Prep.Gold);
            Picks.Refresh(run.Prep.Bonuses);
        }
    }
}
