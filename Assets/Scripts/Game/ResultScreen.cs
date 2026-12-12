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
    /// of every unit's totals, and the Replay and Continue buttons. In a run it also shows the gold, the hearts (the counter drops by the
    /// hearts paid for the fallen a moment after the card appears), and after a loss a line that the party tries again, with Retry in
    /// place of Continue. The layout is in Battle.uxml and the texts come from GameText; the recap numbers come from
    /// <see cref="FightRecap"/>, and only the seconds are worked out here.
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

        [SerializeField, Min(0f), Tooltip("Real seconds the board stays uncovered after a level-up, so its pop and the stats gained can be read before the card appears.")]
        private float levelUpReadSeconds = 1.5f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds for earned gold to rise into the result summary.")]
        private float rewardArrivalSeconds = 0.3f;

        [SerializeField, Min(0f), Tooltip("How far in panel pixels earned gold rises into its resting spot.")]
        private float rewardRisePixels = 12f;

        private const string HEARTS_LESSON_KEY = "hearts_first_explanation";

        [Header("Run hearts")]
        [SerializeField, Tooltip("Plays the sound of the hearts paid for the fallen.")]
        private SoundPlayer sounds;

        [SerializeField, Tooltip("The effect library the hearts counter's flipbook effects come from.")]
        private EffectLibrary effectLibrary;

        [SerializeField, Min(0f), Tooltip("Real seconds after the card appears before the hearts counter drops by the hearts paid for the fallen.")]
        private float heartsDropDelaySeconds = 0.7f;

        [SerializeField, Tooltip("The hearts counter of the card: how it drops when the fallen are paid for.")]
        private HeartsFeedbackSettings hearts = new HeartsFeedbackSettings();

        private VisualElement overlay;
        private Label banner;
        private Label subtitle;
        private Button continueButton;
        private Label runHeartsPaid;
        private IVisualElementScheduledItem pendingHeartsDrop;
        private VisualElement recapRows;
        private VisualElement runRow;
        private Label runGold;
        private Label runPickpocket;
        private Label runNote;
        private Label heartsLesson;
        private HeartsView heartsView;
        private RunFightSummary? runSummary;
        private IVisualElementScheduledItem pendingShow;
        private float levelUpsReadAt;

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
            if (RunSession.Current?.Active?.CurrentStop?.Type == StopType.Fight)
            {
                root.Insert(0, new ShardEmbers());
            }

            overlay = root.Q("result-overlay");
            banner = root.Q<Label>("result-banner");
            subtitle = root.Q<Label>("result-subtitle");
            recapRows = root.Q("recap-rows");
            runRow = root.Q("run-row");
            runGold = root.Q<Label>("run-gold");
            runPickpocket = root.Q<Label>("run-pickpocket");
            runNote = root.Q<Label>("run-note");
            heartsLesson = root.Q<Label>("hearts-lesson");
            runHeartsPaid = root.Q<Label>("run-hearts-paid");
            heartsView = new HeartsView(root.Q("run-hearts"), hearts, new PanelEffects(root.Q("result-effects"), effectLibrary));

            Button replayButton = root.Q<Button>("replay-button");
            replayButton.text = GameText.Get("replay.button");
            replayButton.clicked += playback.Replay;

            continueButton = root.Q<Button>("continue-button");
            continueButton.clicked += Continue;

            Hide();
        }

        /// <summary>Sets what the result says about a run: the gold the fight paid, the hearts left and how many units fell. Null (the practice loop) shows none.</summary>
        public void SetRunSummary(RunFightSummary? summary)
        {
            runSummary = summary;
        }

        /// <summary>A unit on the board has just levelled up: the card holds back until what it gained has been read.</summary>
        public void WaitForLevelUps()
        {
            levelUpsReadAt = Time.unscaledTime + levelUpReadSeconds;
        }

        private void Continue()
        {
            Hide();
            OnContinueClicked?.Invoke();
        }

        private void HandleFightEnded(BattleResult result)
        {
            ShowAfter(result, bannerDelaySeconds);
        }

        private void ShowAfter(BattleResult result, float seconds)
        {
            pendingShow = overlay.schedule.Execute(() =>
            {
                float levelUpWait = levelUpsReadAt - Time.unscaledTime;
                if (levelUpWait > 0f)
                {
                    ShowAfter(result, levelUpWait);
                    return;
                }

                Show(result);
            }).StartingIn((long)(seconds * 1000f));
        }

        private void Show(BattleResult result)
        {
            ShowBanner(result.Winner);
            ShowRetry(runSummary.HasValue && !runSummary.Value.IsWin);
            BuildRecap(FightRecap.Build(result));
            ShowRunSummary();
            overlay.style.display = DisplayStyle.Flex;
            overlay.schedule.Execute(() => overlay.AddToClassList(VISIBLE_CLASS)).StartingIn(50);
        }

        private void Hide()
        {
            pendingShow?.Pause();
            pendingHeartsDrop?.Pause();
            overlay.RemoveFromClassList(VISIBLE_CLASS);
            overlay.style.display = DisplayStyle.None;
        }

        /// <summary>The run row of the card: the gold gained, the hearts (dropping by those paid for the fallen), and a note about the units that fell.</summary>
        private void ShowRunSummary()
        {
            runRow.style.display = runSummary.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            heartsLesson.style.display = DisplayStyle.None;
            if (!runSummary.HasValue)
            {
                return;
            }

            RunFightSummary summary = runSummary.Value;
            runGold.text = GameText.Format("result.gold_gained", summary.GoldGained);
            if (summary.GoldGained > 0)
            {
                PanelMotion.RiseIn(runGold, rewardArrivalSeconds, rewardRisePixels);
            }

            runPickpocket.text = GameText.Format("result.pickpocket", summary.PickpocketGold);
            runPickpocket.style.display = summary.PickpocketGold > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            ShowHeartsPaid(summary);
            runNote.text = NoteOf(summary);
            if (summary.FallenCount > 0 && !PlayerPrefs.HasKey(HEARTS_LESSON_KEY))
            {
                heartsLesson.text = GameText.Get("tutorial.hearts");
                heartsLesson.style.display = DisplayStyle.Flex;
                PlayerPrefs.SetInt(HEARTS_LESSON_KEY, 1);
                PlayerPrefs.Save();
            }
            runNote.style.display = string.IsNullOrEmpty(runNote.text) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>The counter starts at the hearts before the fight and drops by those paid a moment later, with "Hearts spent" beside it.</summary>
        private void ShowHeartsPaid(RunFightSummary summary)
        {
            bool isPaid = summary.HeartsPaid > 0;
            runHeartsPaid.text = isPaid ? GameText.Format("result.hearts_paid", summary.HeartsPaid) : string.Empty;
            runHeartsPaid.style.display = isPaid ? DisplayStyle.Flex : DisplayStyle.None;
            heartsView.Show(summary.Hearts + summary.HeartsPaid);
            if (!isPaid)
            {
                return;
            }

            pendingHeartsDrop = overlay.schedule.Execute(() =>
            {
                heartsView.Update(summary.Hearts);
                sounds.Play(SoundCue.HeartSpent);
            }).StartingIn((long)(heartsDropDelaySeconds * 1000f));
        }

        /// <summary>After a run's loss the card says the party tries again and Continue reads Retry; otherwise the usual Continue.</summary>
        private void ShowRetry(bool isRetry)
        {
            subtitle.text = isRetry ? GameText.Get("result.retry_note") : string.Empty;
            subtitle.style.display = isRetry ? DisplayStyle.Flex : DisplayStyle.None;
            continueButton.text = GameText.Get(isRetry ? "result.retry" : "continue.button");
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
                playback.TryGetPortrait(unit.Id, out Sprite portrait, out Color tint);
                VisualElement row = BuildRow(
                    new[]
                    {
                        GameText.Get(unit.Name),
                        unit.DamageDealt.ToString(CultureInfo.InvariantCulture),
                        unit.DamageTaken.ToString(CultureInfo.InvariantCulture),
                        unit.HealingDone.ToString(CultureInfo.InvariantCulture),
                        FormatDeath(unit)
                    },
                    teamClass,
                    portrait,
                    tint);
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

        private static VisualElement BuildRow(string[] cells, string rowClass, Sprite portrait = null, Color tint = default)
        {
            var row = new VisualElement();
            row.AddToClassList(ROW_CLASS);
            row.AddToClassList(rowClass);
            var nameCell = new VisualElement();
            nameCell.AddToClassList(NAME_CELL_CLASS);
            if (portrait != null)
            {
                var icon = new VisualElement { pickingMode = PickingMode.Ignore };
                icon.AddToClassList("recap-portrait");
                UnitIcons.ShowShape(icon, portrait, tint);
                nameCell.Add(icon);
            }

            var name = new Label(cells[0]);
            name.AddToClassList(CELL_CLASS);
            name.AddToClassList("recap-name");
            nameCell.Add(name);
            row.Add(nameCell);
            for (int i = 1; i < cells.Length; i++)
            {
                var cell = new Label(cells[i]);
                cell.AddToClassList(CELL_CLASS);
                cell.AddToClassList(NUMBER_CELL_CLASS);
                row.Add(cell);
            }

            return row;
        }
    }
}
