using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>The prep screen's top bar: round (or floor), hearts in a run, gold, party level with its XP bar, units placed out of the board size, FIGHT, and in a run the leader and boons.</summary>
    public sealed class TopBarView
    {
        private const string FULL_CLASS = "chip--full";

        private readonly BattleFlow loop;
        private readonly Label roundLabel;
        private readonly VisualElement heartsChip;
        private readonly HeartsView hearts;
        private readonly Label levelLabel;
        private readonly Label xpLabel;
        private readonly Label unitsLabel;
        private readonly VisualElement levelChip;
        private readonly Button fightButton;
        private readonly RunPicksBar picks;

        public TopBarView(VisualElement root, BattleFlow loop, GoldCounterSettings goldSettings, XpBarSettings xpSettings, HeartsFeedbackSettings heartsSettings, PanelEffects effects)
        {
            this.loop = loop;
            roundLabel = root.Q<Label>("round-label");
            heartsChip = root.Q("hearts-chip");
            Hearts = new HeartsView(heartsChip, heartsSettings, effects);
            levelLabel = root.Q<Label>("level-label");
            xpLabel = root.Q<Label>("xp-label");
            unitsLabel = root.Q<Label>("units-label");
            levelChip = root.Q("level-chip");
            Gold = new GoldCounter(root.Q<Label>("gold-label"), goldSettings);
            XpBar = new XpBar(root.Q("xp-fill"), xpSettings);
            fightButton = root.Q<Button>("fight-button");
            fightButton.text = GameText.Get("fight.button");
            fightButton.clicked += loop.StartFight;
            picks = new RunPicksBar(root.Q("run-picks"), root.Q("picks-hover"));
        }

        public GoldCounter Gold { get; }

        /// <summary>The hearts counter (shown in a run only).</summary>
        public HeartsView Hearts { get; }
        public XpBar XpBar { get; }

        /// <summary>The "Units 3/3" chip.</summary>
        public VisualElement UnitsChip => unitsLabel;

        /// <summary>The chip with the party level and its XP bar.</summary>
        public VisualElement LevelChip => levelChip;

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

            if (state.Party.IsMax)
            {
                levelLabel.text = GameText.Format("level.max", state.Party.Level);
                xpLabel.text = GameText.Get("xp.max");
                XpBar.Show(1f);
            }
            else
            {
                levelLabel.text = GameText.Format("level.label", state.Party.Level);
                xpLabel.text = GameText.Format("xp.label", state.Party.Xp, state.Party.XpToNext);
                XpBar.Show((float)state.Party.Xp / state.Party.XpToNext);
            }

            int placed = state.Roster.BoardCount;
            unitsLabel.text = GameText.Format("units.label", placed, state.Party.BoardSize);
            unitsLabel.EnableInClassList(FULL_CLASS, placed >= state.Party.BoardSize);
            fightButton.SetEnabled(loop.CanFight);
            picks.SetVisible(loop.IsRun);
            if (loop.IsRun)
            {
                picks.Refresh(state.Bonuses);
            }
        }
    }
}
