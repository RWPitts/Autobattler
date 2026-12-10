using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>Guides the first two campaign fights using the normal prep controls.</summary>
    internal sealed class OpeningTutorialView
    {
        private const string DONE_KEY = "opening_tutorial_done";
        private const string EMPHASIS_CLASS = "opening-tutorial-emphasis";

        private readonly BattleFlow loop;
        private readonly BoardFocus focus;
        private readonly ISettingsStorage storage;
        private readonly VisualElement panel;
        private readonly Label prompt;
        private readonly Button fight;
        private readonly Button[] dice = new Button[RunRules.DICE_COUNT];
        private string lesson;
        private TeamSetup positioningEnemy;
        private bool turnedOnTargets;

        public OpeningTutorialView(VisualElement root, BattleFlow loop, BoardFocus focus, ISettingsStorage storage)
        {
            this.loop = loop;
            this.focus = focus;
            this.storage = storage;
            panel = root.Q("opening-tutorial");
            prompt = panel.Q<Label>("opening-tutorial-text");
            Button skip = panel.Q<Button>("opening-tutorial-skip");
            skip.text = GameText.Get("tutorial.skip");
            skip.clicked += Finish;
            fight = root.Q<Button>("fight-button");
            for (int die = 0; die < dice.Length; die++)
            {
                dice[die] = root.Q<Button>("die-" + die);
            }
        }

        public static bool IsDone(ISettingsStorage storage) =>
            storage.TryGetInt(DONE_KEY, out int done) && done == 1;

        public void BeginPrep()
        {
            lesson = IsDone(storage) ? null : loop.Run?.CurrentStop?.GroupId;
            if (lesson == OpeningTutorial.POSITION_GROUP)
            {
                positioningEnemy = loop.Run.CurrentGroup.BuildTeam(loop.Catalog.DefinitionOf, loop.Run.CurrentStop.Id.Floor);
                if (!focus.ShowAllTargets)
                {
                    turnedOnTargets = true;
                    focus.SetShowAllTargets(true);
                }
            }

            Refresh();
        }

        public void LeavePrep()
        {
            if (lesson == OpeningTutorial.POSITION_GROUP && loop.Phase == BattlePhase.Fight)
            {
                Finish();
                return;
            }

            Clear();
        }

        public void Refresh()
        {
            string key = null;
            int recruitDie = -1;
            if (lesson == OpeningTutorial.RECRUIT_GROUP)
            {
                int boardCount = loop.State.Roster.BoardCount;
                if (boardCount >= 2 || (boardCount > 0 && loop.State.Dice.RollsLeft == 0 && !HasBenchUnit()))
                {
                    key = "tutorial.fight";
                }
                else if (HasBenchUnit())
                {
                    key = "tutorial.place";
                }
                else if (loop.State.Dice.RollsLeft > 0)
                {
                    recruitDie = RecruitDie();
                    key = recruitDie >= 0 ? "tutorial.recruit" : "tutorial.claim";
                }
            }
            else if (lesson == OpeningTutorial.POSITION_GROUP)
            {
                key = PositioningPrompt();
            }

            panel.style.display = key == null ? DisplayStyle.None : DisplayStyle.Flex;
            prompt.text = key == null ? string.Empty : GameText.Get(key);
            fight.EnableInClassList(EMPHASIS_CLASS, key == "tutorial.fight");
            for (int die = 0; die < dice.Length; die++)
            {
                dice[die].EnableInClassList(EMPHASIS_CLASS, die == recruitDie);
            }
        }

        private string PositioningPrompt()
        {
            TeamSetup allies = loop.State.BuildTeam(loop.Catalog.DefinitionOf);
            if (allies.Placements.Count < 2)
            {
                return "tutorial.position_basic";
            }

            int target = FirstTargets.Of(allies, positioningEnemy)[allies.Placements.Count];
            return target != FirstTargets.NONE && allies.Placements[target].Definition.Name == OpeningTutorial.STARTER_ID
                ? "tutorial.position_covered"
                : "tutorial.position";
        }

        private int RecruitDie()
        {
            for (int die = 0; die < dice.Length; die++)
            {
                if (loop.State.Dice.CardAt(die)?.Id == OpeningTutorial.RECRUIT_ID)
                {
                    return die;
                }
            }

            return -1;
        }

        private bool HasBenchUnit()
        {
            for (int index = 0; index < RunRules.BENCH_SLOTS; index++)
            {
                if (loop.State.Roster.Get(Slot.Bench(index)) != null)
                {
                    return true;
                }
            }

            return false;
        }

        private void Finish()
        {
            storage.SetInt(DONE_KEY, 1);
            storage.Flush();
            Clear();
        }

        private void Clear()
        {
            lesson = null;
            positioningEnemy = null;
            if (turnedOnTargets)
            {
                turnedOnTargets = false;
                focus.SetShowAllTargets(false);
            }

            Refresh();
        }
    }
}
