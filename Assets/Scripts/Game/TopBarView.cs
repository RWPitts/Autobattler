using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>The prep screen's top bar: round (or floor), hearts in a run, gold, units placed out of the board size, FIGHT, and in a run the leader and boons.</summary>
    public sealed class TopBarView
    {
        private const string FULL_CLASS = "chip--full";

        private readonly BattleFlow loop;
        private readonly Label roundLabel;
        private readonly VisualElement heartsChip;
        private readonly HeartsView hearts;
        private readonly Label unitsLabel;
        private readonly Button fightButton;
        private readonly RunPicksBar picks;

        public TopBarView(VisualElement root, BattleFlow loop, GoldCounterSettings goldSettings, HeartsFeedbackSettings heartsSettings, PanelEffects effects)
        {
            this.loop = loop;
            roundLabel = root.Q<Label>("round-label");
            heartsChip = root.Q("hearts-chip");
            Hearts = new HeartsView(heartsChip, heartsSettings, effects);
            unitsLabel = root.Q<Label>("units-label");
            root.Q("level-chip").style.display = DisplayStyle.None;
            Gold = new GoldCounter(root.Q<Label>("gold-label"), goldSettings);
            fightButton = root.Q<Button>("fight-button");
            fightButton.text = GameText.Get("fight.button");
            fightButton.clicked += loop.StartFight;
            picks = new RunPicksBar(root.Q("run-picks"), root.Q("picks-hover"));
        }

        public GoldCounter Gold { get; }

        /// <summary>The hearts counter (shown in a run only).</summary>
        public HeartsView Hearts { get; }

        /// <summary>The "Units 3/3" chip.</summary>
        public VisualElement UnitsChip => unitsLabel;

        public void Refresh()
        {
            var state = loop.State;
            roundLabel.text = loop.ProgressText;
            heartsChip.style.display = loop.IsRun ? DisplayStyle.Flex : DisplayStyle.None;
            if (loop.IsRun)
            {
                Hearts.Update(loop.Hearts);
            }

            Gold.Show(state.Gold);

            int placed = state.Roster.BoardCount;
            unitsLabel.text = GameText.Format("units.label", placed, state.BoardSize);
            unitsLabel.EnableInClassList(FULL_CLASS, placed >= state.BoardSize);
            fightButton.SetEnabled(loop.CanFight);
            picks.SetVisible(loop.IsRun);
            if (loop.IsRun)
            {
                picks.Refresh(state.Bonuses);
            }
        }
    }
}
