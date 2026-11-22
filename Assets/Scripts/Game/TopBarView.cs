using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>The prep screen's top bar: round, gold, party level with its XP bar, units placed out of the board size, and FIGHT.</summary>
    public sealed class TopBarView
    {
        private const string PULSE_CLASS = "chip--pulse";
        private const string FULL_CLASS = "chip--full";
        private const long PULSE_MILLISECONDS = 160;

        private readonly PracticeLoop loop;
        private readonly Label roundLabel;
        private readonly Label goldLabel;
        private readonly Label levelLabel;
        private readonly Label xpLabel;
        private readonly Label unitsLabel;
        private readonly VisualElement xpFill;
        private readonly Button fightButton;
        private int shownGold = -1;

        public TopBarView(VisualElement root, PracticeLoop loop)
        {
            this.loop = loop;
            roundLabel = root.Q<Label>("round-label");
            goldLabel = root.Q<Label>("gold-label");
            levelLabel = root.Q<Label>("level-label");
            xpLabel = root.Q<Label>("xp-label");
            unitsLabel = root.Q<Label>("units-label");
            xpFill = root.Q("xp-fill");
            fightButton = root.Q<Button>("fight-button");
            fightButton.text = GameText.Get("fight.button");
            fightButton.clicked += loop.StartFight;
        }

        public void Refresh()
        {
            var state = loop.State;
            roundLabel.text = GameText.Format("round.label", loop.Round);
            ShowGold(state.Gold);

            if (state.Party.IsMax)
            {
                levelLabel.text = GameText.Format("level.max", state.Party.Level);
                xpLabel.text = GameText.Get("xp.max");
                xpFill.style.width = Length.Percent(100f);
            }
            else
            {
                levelLabel.text = GameText.Format("level.label", state.Party.Level);
                xpLabel.text = GameText.Format("xp.label", state.Party.Xp, state.Party.XpToNext);
                xpFill.style.width = Length.Percent(100f * state.Party.Xp / state.Party.XpToNext);
            }

            int placed = state.Roster.BoardCount;
            unitsLabel.text = GameText.Format("units.label", placed, state.Party.BoardSize);
            unitsLabel.EnableInClassList(FULL_CLASS, placed >= state.Party.BoardSize);
            fightButton.SetEnabled(loop.CanFight);
        }

        private void ShowGold(int gold)
        {
            goldLabel.text = GameText.Format("gold.label", gold);
            if (shownGold >= 0 && shownGold != gold)
            {
                goldLabel.AddToClassList(PULSE_CLASS);
                goldLabel.schedule.Execute(() => goldLabel.RemoveFromClassList(PULSE_CLASS)).StartingIn(PULSE_MILLISECONDS);
            }

            shownGold = gold;
        }
    }
}
