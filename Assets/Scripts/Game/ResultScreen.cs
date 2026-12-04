using System;
using System.Collections.Generic;
using System.Globalization;
using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// What the screen shows after a fight: a Victory or Defeat banner (team A is the player; both sides down is a defeat), a recap table
    /// of every unit's totals, and the Replay and Continue buttons. The layout is in Battle.uxml and the texts come from GameText;
    /// the recap numbers come from <see cref="FightRecap"/>, and only the seconds are worked out here.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class ResultScreen : MonoBehaviour
    {
        private const string VISIBLE_CLASS = "result-overlay--visible";
        private const string ROW_CLASS = "recap-row";
        private const string CELL_CLASS = "recap-cell";
        private const string NAME_CELL_CLASS = "recap-cell--name";
        private const string NUMBER_CELL_CLASS = "recap-cell--number";
        private const string HEADER_ROW_CLASS = "recap-row--header";
        private const string TEAM_TITLE_CLASS = "recap-team-title";

        [SerializeField, Tooltip("The playback whose fight is summed up and replayed.")]
        private BattlePlayback playback;

        [SerializeField, Min(0f), Tooltip("Real seconds between the end of the fight and the banner appearing.")]
        private float bannerDelaySeconds = 0.5f;

        private VisualElement overlay;
        private Label banner;
        private VisualElement recapRows;
        private VisualElement runRow;
        private Label runGold;
        private Label runPickpocket;
        private Label runNote;
        private HeartsView heartsView;
        private RunFightSummary? runSummary;
        private IVisualElementScheduledItem pendingShow;

        /// <summary>Raised when the player presses Continue to leave the result and go on to the next round.</summary>
        public event Action OnContinueClicked;

        private void OnEnable()
        {
            playback.OnFightEnded += HandleFightEnded;
            playback.OnReplayStarted += Hide;
        }

        private void OnDisable()
        {
            playback.OnFightEnded -= HandleFightEnded;
            playback.OnReplayStarted -= Hide;
        }

        private void Start()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            overlay = root.Q("result-overlay");
            banner = root.Q<Label>("result-banner");
            recapRows = root.Q("recap-rows");
            runRow = root.Q("run-row");
            runGold = root.Q<Label>("run-gold");
            runPickpocket = root.Q<Label>("run-pickpocket");
            runNote = root.Q<Label>("run-note");
            heartsView = new HeartsView(root.Q("run-hearts"));

            Button replayButton = root.Q<Button>("replay-button");
            replayButton.text = GameText.Get("replay.button");
            replayButton.clicked += playback.Replay;

            Button continueButton = root.Q<Button>("continue-button");
            continueButton.text = GameText.Get("continue.button");
            continueButton.clicked += Continue;

            Hide();
        }

        /// <summary>Sets what the result says about a run: the gold the fight paid, the hearts left and how many units fell. Null (the practice loop) shows none.</summary>
        public void SetRunSummary(RunFightSummary? summary)
        {
            runSummary = summary;
        }

        private void Continue()
        {
            Hide();
            OnContinueClicked?.Invoke();
        }

        private void HandleFightEnded(BattleResult result)
        {
            pendingShow = overlay.schedule.Execute(() => Show(result)).StartingIn((long)(bannerDelaySeconds * 1000f));
        }

        private void Show(BattleResult result)
        {
            ShowBanner(result.Winner);
            BuildRecap(FightRecap.Build(result));
            ShowRunSummary();
            overlay.style.display = DisplayStyle.Flex;
            overlay.schedule.Execute(() => overlay.AddToClassList(VISIBLE_CLASS)).StartingIn(50);
        }

        private void Hide()
        {
            pendingShow?.Pause();
            overlay.RemoveFromClassList(VISIBLE_CLASS);
            overlay.style.display = DisplayStyle.None;
        }

        /// <summary>The run row of the card: the gold gained, the hearts, and a note about the units that fell.</summary>
        private void ShowRunSummary()
        {
            runRow.style.display = runSummary.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            if (!runSummary.HasValue)
            {
                return;
            }

            RunFightSummary summary = runSummary.Value;
            runGold.text = GameText.Format("result.gold_gained", summary.GoldGained);
            runPickpocket.text = GameText.Format("result.pickpocket", summary.PickpocketGold);
            runPickpocket.style.display = summary.PickpocketGold > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            heartsView.Show(summary.Hearts);
            runNote.text = NoteOf(summary);
            runNote.style.display = string.IsNullOrEmpty(runNote.text) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private static string NoteOf(RunFightSummary summary)
        {
            return summary.FallenCount > 0 ? GameText.Format("result.fallen_note", summary.FallenCount) : string.Empty;
        }

        private void ShowBanner(BattleWinner winner)
        {
            bool isVictory = winner == BattleWinner.TeamA;
            banner.text = GameText.Get(isVictory ? "result.victory" : "result.defeat");
            banner.EnableInClassList("result-banner--victory", isVictory);
            banner.EnableInClassList("result-banner--defeat", !isVictory);
        }

        private void BuildRecap(FightRecap recap)
        {
            recapRows.Clear();
            recapRows.Add(BuildRow(
                new[]
                {
                    GameText.Get("recap.column.unit"),
                    GameText.Get("recap.column.damage_dealt"),
                    GameText.Get("recap.column.damage_taken"),
                    GameText.Get("recap.column.healing_done"),
                    GameText.Get("recap.column.died_at")
                },
                HEADER_ROW_CLASS));
            AddTeam("recap.team_a", "recap-row--team-a", recap.TeamA);
            AddTeam("recap.team_b", "recap-row--team-b", recap.TeamB);
        }

        private void AddTeam(string titleKey, string teamClass, IReadOnlyList<UnitRecap> units)
        {
            var title = new Label(GameText.Get(titleKey));
            title.AddToClassList(TEAM_TITLE_CLASS);
            recapRows.Add(title);

            foreach (UnitRecap unit in units)
            {
                VisualElement row = BuildRow(
                    new[]
                    {
                        GameText.Get(unit.Name),
                        unit.DamageDealt.ToString(CultureInfo.InvariantCulture),
                        unit.DamageTaken.ToString(CultureInfo.InvariantCulture),
                        unit.HealingDone.ToString(CultureInfo.InvariantCulture),
                        FormatDeath(unit)
                    },
                    teamClass);
                recapRows.Add(row);
            }
        }

        private static string FormatDeath(UnitRecap unit)
        {
            if (unit.Survived)
            {
                return GameText.Get("recap.survived");
            }

            return string.Format(CultureInfo.InvariantCulture, GameText.Get("recap.seconds_format"), BattleTime.TickToSeconds(unit.DeathTick));
        }

        private static VisualElement BuildRow(string[] cells, string rowClass)
        {
            var row = new VisualElement();
            row.AddToClassList(ROW_CLASS);
            row.AddToClassList(rowClass);
            for (int i = 0; i < cells.Length; i++)
            {
                var cell = new Label(cells[i]);
                cell.AddToClassList(CELL_CLASS);
                cell.AddToClassList(i == 0 ? NAME_CELL_CLASS : NUMBER_CELL_CLASS);
                row.Add(cell);
            }

            return row;
        }
    }
}
