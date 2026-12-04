using System;
using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>The lengths, strengths and colours of the Fallen screen's feedback: a unit coming back, a unit let go.</summary>
    [Serializable]
    public sealed class FallenFeedbackSettings
    {
        [Header("A unit comes back")]
        [SerializeField, Min(0.05f), Tooltip("Real seconds the unit takes to pop back in.")]
        private float backPopSeconds = 0.45f;

        [SerializeField, Min(1f), Tooltip("How much bigger than its size the unit swells when it comes back.")]
        private float backPopOvershoot = 1.7f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds the warm flash over the returning unit lasts.")]
        private float backFlashSeconds = 0.45f;

        [SerializeField, Tooltip("The colour of the flash and the sparkles of a unit coming back.")]
        private Color backColor = new Color(1f, 0.82f, 0.45f, 0.65f);

        [SerializeField, Min(0), Tooltip("Sparkles thrown out of a unit that comes back.")]
        private int backSparkleCount = 14;

        [SerializeField, Min(0f), Tooltip("Pixels per second of the fastest sparkle.")]
        private float backSparkleSpeed = 190f;

        [SerializeField, Min(1f), Tooltip("Pixels across of a sparkle.")]
        private float backSparkleSize = 8f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds a sparkle lasts.")]
        private float backSparkleSeconds = 0.65f;

        [Header("A unit is let go")]
        [SerializeField, Min(0.05f), Tooltip("Real seconds the unit takes to fade and grey out.")]
        private float letGoFadeSeconds = 0.5f;

        [SerializeField, Range(0f, 1f), Tooltip("How faint the unit gets when it is let go (1 is not at all).")]
        private float letGoOpacity = 0.35f;

        [SerializeField, Tooltip("The grey the unit turns when it is let go.")]
        private Color letGoColor = new Color(0.45f, 0.46f, 0.5f, 1f);

        [SerializeField, Min(0f), Tooltip("Pixels its row sinks before settling back when the unit is let go.")]
        private float letGoSettlePixels = 10f;

        public float BackPopSeconds => backPopSeconds;
        public float BackPopOvershoot => backPopOvershoot;
        public float BackFlashSeconds => backFlashSeconds;
        public Color BackColor => backColor;
        public int BackSparkleCount => backSparkleCount;
        public float BackSparkleSpeed => backSparkleSpeed;
        public float BackSparkleSize => backSparkleSize;
        public float BackSparkleSeconds => backSparkleSeconds;
        public float LetGoFadeSeconds => letGoFadeSeconds;
        public float LetGoOpacity => letGoOpacity;
        public Color LetGoColor => letGoColor;
        public float LetGoSettlePixels => letGoSettlePixels;
    }

    /// <summary>
    /// The Fallen screen, shown in the Battle scene after a result whose fallen cost more hearts than are left (and when a run
    /// saved there resumes): each fallen unit with its icon, name and rank, a Bring back button that says its cost in hearts, and a Let go
    /// button, then the hearts left and Confirm. Every choice is a call to the <see cref="RunState"/>; this only shows the
    /// answer, with a sound, a motion and particles for each.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class FallenScreen : MonoBehaviour
    {
        private const string VISIBLE_CLASS = "fallen-overlay--visible";
        private const string ROW_CLASS = "fallen-row";
        private const string BACK_CLASS = "fallen-row--back";
        private const string GONE_CLASS = "fallen-row--gone";
        private const string CHOSEN_CLASS = "fallen-button--chosen";

        [Header("Scene references")]
        [SerializeField, Tooltip("The battle flow: it tells when the Fallen step starts and takes the confirmation.")]
        private BattleFlow loop;

        [SerializeField, Tooltip("Plays the sounds of bringing a unit back and letting one go.")]
        private SoundPlayer sounds;

        [SerializeField, Tooltip("The effect library the screen's flipbook effects come from.")]
        private EffectLibrary effectLibrary;

        [Header("Tuning")]
        [SerializeField, Tooltip("A unit coming back and a unit let go.")]
        private FallenFeedbackSettings feedback = new FallenFeedbackSettings();

        [SerializeField, Tooltip("The hearts counter of this screen: how it dips when hearts are spent and swells when they come back.")]
        private HeartsFeedbackSettings hearts = new HeartsFeedbackSettings();

        private readonly List<RowViews> rows = new List<RowViews>();
        private VisualElement overlay;
        private VisualElement rowsHolder;
        private Label hint;
        private Button confirm;
        private HeartsView heartsView;
        private PanelEffects effects;

        private void Start()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            overlay = root.Q("fallen-overlay");
            rowsHolder = root.Q("fallen-rows");
            hint = root.Q<Label>("fallen-hint");
            effects = new PanelEffects(root.Q("fallen-effects"), effectLibrary);
            heartsView = new HeartsView(root.Q("fallen-hearts"), hearts, effects);
            root.Q<Label>("fallen-title").text = GameText.Get("fallen.title");
            root.Q<Label>("fallen-text").text = GameText.Get("fallen.text");
            root.Q<Label>("fallen-hearts-label").text = GameText.Get("fallen.hearts_left");
            confirm = root.Q<Button>("fallen-confirm");
            confirm.text = GameText.Get("fallen.confirm");
            confirm.clicked += loop.ConfirmFallen;
            loop.OnPhaseChanged += HandlePhaseChanged;
            HandlePhaseChanged();
        }

        private void OnDestroy()
        {
            if (loop != null)
            {
                loop.OnPhaseChanged -= HandlePhaseChanged;
            }
        }

        private void HandlePhaseChanged()
        {
            if (loop.Phase == BattlePhase.Fallen)
            {
                Show();
            }
            else
            {
                Hide();
            }
        }

        private void Show()
        {
            RunState run = loop.Run;
            rowsHolder.Clear();
            rows.Clear();
            for (int i = 0; i < run.Fallen.Count; i++)
            {
                rows.Add(BuildRow(i, run.Fallen[i]));
            }

            heartsView.Show(run.Hearts);
            Refresh();
            overlay.style.display = DisplayStyle.Flex;
            overlay.schedule.Execute(() => overlay.AddToClassList(VISIBLE_CLASS)).StartingIn(50);
        }

        private void Hide()
        {
            overlay.RemoveFromClassList(VISIBLE_CLASS);
            overlay.style.display = DisplayStyle.None;
        }

        private RowViews BuildRow(int index, FallenUnit fallen)
        {
            UnitAsset asset = loop.Catalog.Get(fallen.Unit.Entry.Id);
            var root = new VisualElement();
            root.AddToClassList(ROW_CLASS);

            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("fallen-icon");
            Color tint = asset.IconTint(loop.PlayerColor);
            UnitIcons.ShowShape(icon, asset.PortraitSprite, tint);
            root.Add(icon);

            var info = new VisualElement { pickingMode = PickingMode.Ignore };
            info.AddToClassList("fallen-info");
            var nameLabel = new Label(GameText.Get(asset.NameKey)) { pickingMode = PickingMode.Ignore };
            nameLabel.AddToClassList("fallen-name");
            var rankLabel = new Label(GameText.Format("inspector.rank", fallen.Unit.Rank)) { pickingMode = PickingMode.Ignore };
            rankLabel.AddToClassList("fallen-rank");
            info.Add(nameLabel);
            info.Add(rankLabel);
            root.Add(info);

            var back = new Button(() => BringBack(index));
            back.AddToClassList("fallen-button");
            back.AddToClassList("fallen-button--back");
            root.Add(back);

            var letGo = new Button(() => LetGo(index)) { text = GameText.Get("fallen.let_go") };
            letGo.AddToClassList("fallen-button");
            letGo.AddToClassList("fallen-button--let-go");
            root.Add(letGo);

            rowsHolder.Add(root);
            return new RowViews(root, icon, tint, back, letGo);
        }

        /// <summary>Redraws every row and Confirm from what the run says: the chosen buttons, the costs, what can be afforded.</summary>
        private void Refresh()
        {
            RunState run = loop.Run;
            for (int i = 0; i < rows.Count; i++)
            {
                FallenUnit fallen = run.Fallen[i];
                RowViews row = rows[i];
                bool isBack = fallen.Choice == FallenChoice.BringBack;
                bool isGone = fallen.Choice == FallenChoice.LetGo;
                row.Root.EnableInClassList(BACK_CLASS, isBack);
                row.Root.EnableInClassList(GONE_CLASS, isGone);
                row.Back.text = isBack ? GameText.Get("fallen.coming_back") : BringBackText(fallen.Cost);
                row.Back.EnableInClassList(CHOSEN_CLASS, isBack);
                row.Back.SetEnabled(run.CheckBringBack(i) == RunResult.Ok);
                row.LetGo.EnableInClassList(CHOSEN_CLASS, isGone);
                row.Icon.style.opacity = isGone ? feedback.LetGoOpacity : 1f;
                row.Icon.style.unityBackgroundImageTintColor = isGone ? feedback.LetGoColor : row.Tint;
            }

            RunResult check = run.CheckConfirmFallen();
            confirm.SetEnabled(check == RunResult.Ok);
            hint.text = HintOf(check);
        }

        /// <summary>Why Confirm is off: a unit still has no choice, or a unit let go could still be paid for. Empty when it is on.</summary>
        private static string HintOf(RunResult check)
        {
            switch (check)
            {
                case RunResult.Ok:
                    return string.Empty;
                case RunResult.MustBringBack:
                    return GameText.Get("fallen.hint_must_bring_back");
                default:
                    return GameText.Get("fallen.hint_undecided");
            }
        }

        private static string BringBackText(int cost)
        {
            return cost == 1 ? GameText.Get("fallen.bring_back_one") : GameText.Format("fallen.bring_back", cost);
        }

        private void BringBack(int index)
        {
            RunState run = loop.Run;
            if (run.Fallen[index].Choice == FallenChoice.BringBack || run.BringBack(index) != RunResult.Ok)
            {
                return;
            }

            RowViews row = rows[index];
            sounds.Play(SoundCue.BringBack);
            heartsView.Update(run.Hearts);
            Rect area = row.Icon.worldBound;
            effects.Flash(area, feedback.BackColor, feedback.BackFlashSeconds);
            effects.Burst(area.center, feedback.BackColor, feedback.BackSparkleCount, feedback.BackSparkleSpeed, feedback.BackSparkleSize, feedback.BackSparkleSeconds);
            effects.Play(EffectNames.HEARTS, area.center, area.width);
            Refresh();
            PanelMotion.Pop(row.Icon, feedback.BackPopSeconds, feedback.BackPopOvershoot);
        }

        private void LetGo(int index)
        {
            RunState run = loop.Run;
            if (run.Fallen[index].Choice == FallenChoice.LetGo || run.LetGo(index) != RunResult.Ok)
            {
                return;
            }

            RowViews row = rows[index];
            sounds.Play(SoundCue.LetGo);
            heartsView.Update(run.Hearts);
            Refresh();
            Fade(row);
        }

        /// <summary>The let-go unit fades and greys from its colour while its row sinks a little and settles back.</summary>
        private void Fade(RowViews row)
        {
            Color from = row.Tint;
            PanelTween.Run(
                row.Icon,
                feedback.LetGoFadeSeconds,
                progress =>
                {
                    row.Icon.style.opacity = Mathf.Lerp(1f, feedback.LetGoOpacity, progress);
                    row.Icon.style.unityBackgroundImageTintColor = Color.Lerp(from, feedback.LetGoColor, progress);
                    row.Root.style.translate = new Translate(0f, Mathf.Sin(progress * Mathf.PI) * feedback.LetGoSettlePixels);
                },
                () => row.Root.style.translate = StyleKeyword.Null);
        }

        private readonly struct RowViews
        {
            public RowViews(VisualElement root, VisualElement icon, Color tint, Button back, Button letGo)
            {
                Root = root;
                Icon = icon;
                Tint = tint;
                Back = back;
                LetGo = letGo;
            }

            public VisualElement Root { get; }
            public VisualElement Icon { get; }

            /// <summary>The icon's own colour: the portrait's colours, or the team tint for a monster shape.</summary>
            public Color Tint { get; }
            public Button Back { get; }
            public Button LetGo { get; }
        }
    }
}
