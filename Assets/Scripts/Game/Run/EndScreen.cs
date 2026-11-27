using System;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>The lengths, strengths and colours of the feedback of the end screens: the banner and the particles of a win or a loss.</summary>
    [Serializable]
    public sealed class EndFeedbackSettings
    {
        [SerializeField, Min(0.05f), Tooltip("Real seconds the banner takes to pop in.")]
        private float bannerPopSeconds = 0.7f;

        [SerializeField, Min(1f), Tooltip("How much bigger than its size the banner swells before it settles.")]
        private float bannerOvershoot = 1.5f;

        [SerializeField, Min(1), Tooltip("How many bursts of particles go off, one after the other.")]
        private int burstWaves = 5;

        [SerializeField, Min(0f), Tooltip("Real seconds between one burst and the next.")]
        private float waveGapSeconds = 0.22f;

        [SerializeField, Min(0), Tooltip("Particles in each burst.")]
        private int burstCount = 30;

        [SerializeField, Min(0f), Tooltip("Pixels per second of the fastest particle.")]
        private float burstSpeed = 520f;

        [SerializeField, Min(1f), Tooltip("Pixels across of a particle.")]
        private float burstSize = 12f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds a particle lasts.")]
        private float burstSeconds = 1.3f;

        [SerializeField, Tooltip("The colours the particles of a win take, in turn.")]
        private Color[] victoryColors =
        {
            new Color(0.949f, 0.702f, 0.239f, 1f),
            new Color(1f, 0.945f, 0.839f, 1f),
            new Color(0.55f, 0.8f, 1f, 1f),
            new Color(1f, 0.6f, 0.4f, 1f),
        };

        [SerializeField, Tooltip("The colours the particles of a loss take, in turn.")]
        private Color[] defeatColors =
        {
            new Color(0.55f, 0.2f, 0.22f, 1f),
            new Color(0.21f, 0.2f, 0.37f, 1f),
            new Color(0.102f, 0.078f, 0.149f, 1f),
        };

        public float BannerPopSeconds => bannerPopSeconds;
        public float BannerOvershoot => bannerOvershoot;
        public int BurstWaves => burstWaves;
        public float WaveGapSeconds => waveGapSeconds;
        public int BurstCount => burstCount;
        public float BurstSpeed => burstSpeed;
        public float BurstSize => burstSize;
        public float BurstSeconds => burstSeconds;
        public Color[] VictoryColors => victoryColors;
        public Color[] DefeatColors => defeatColors;
    }

    /// <summary>
    /// The end of a run: "Act 1 cleared" or "Defeat" with the floor reached and the fights won, lost and drawn, and a button back to the
    /// start screen. The banner pops in with a sound and waves of particles.
    /// </summary>
    public sealed class EndScreen
    {
        private const string VICTORY_CLASS = "end-banner--victory";
        private const string DEFEAT_CLASS = "end-banner--defeat";
        private const string STAT_CLASS = "end-stat";
        private const long LAYOUT_WAIT_MILLISECONDS = 80;

        private readonly VisualElement screen;
        private readonly Label banner;
        private readonly Label subtitle;
        private readonly VisualElement stats;
        private readonly PanelEffects effects;
        private readonly SoundPlayer sounds;
        private readonly EndFeedbackSettings settings;

        public EndScreen(VisualElement root, PanelEffects effects, SoundPlayer sounds, EndFeedbackSettings settings, Action onBack)
        {
            screen = root.Q("end-screen");
            banner = screen.Q<Label>("end-banner");
            subtitle = screen.Q<Label>("end-subtitle");
            stats = screen.Q("end-stats");
            this.effects = effects;
            this.sounds = sounds;
            this.settings = settings;
            Button back = screen.Q<Button>("end-back");
            back.text = GameText.Get("end.back");
            back.clicked += () => onBack();
        }

        public void Show(RunState run)
        {
            bool isWin = run.Status == RunStatus.Won;
            banner.text = GameText.Get(isWin ? "end.victory" : "end.defeat");
            banner.EnableInClassList(VICTORY_CLASS, isWin);
            banner.EnableInClassList(DEFEAT_CLASS, !isWin);
            subtitle.text = GameText.Get(isWin ? "end.victory_sub" : "end.defeat_sub");
            stats.Clear();
            AddStat(GameText.Format("end.stops_travelled", run.FloorReached, RunRules.BOSS_FLOOR));
            AddStat(GameText.Format("end.fights_won", run.FightsWon));
            AddStat(GameText.Format("end.fights_lost", run.FightsLost));
            AddStat(GameText.Format("end.fights_drawn", run.FightsDrawn));
            screen.style.display = DisplayStyle.Flex;

            sounds.Play(isWin ? SoundCue.RunVictory : SoundCue.RunDefeat);
            PanelMotion.Pop(banner, settings.BannerPopSeconds, settings.BannerOvershoot);
            Color[] colors = isWin ? settings.VictoryColors : settings.DefeatColors;
            for (int wave = 0; wave < settings.BurstWaves; wave++)
            {
                int index = wave;
                long delay = LAYOUT_WAIT_MILLISECONDS + (long)(wave * settings.WaveGapSeconds * 1000f);
                screen.schedule.Execute(() => Burst(colors[index % colors.Length], index, isWin)).StartingIn(delay);
            }
        }

        public void Hide()
        {
            screen.style.display = DisplayStyle.None;
        }

        private void AddStat(string text)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(STAT_CLASS);
            stats.Add(label);
        }

        /// <summary>One burst: a win throws confetti up from low points across the screen, a loss lets grey ash drift from high ones.</summary>
        private void Burst(Color color, int wave, bool isWin)
        {
            Rect area = screen.worldBound;
            float x = area.x + area.width * (wave + 1f) / (settings.BurstWaves + 1f);
            float y = area.y + area.height * (isWin ? 0.7f : 0.3f);
            effects.Burst(new Vector2(x, y), color, settings.BurstCount, settings.BurstSpeed, settings.BurstSize, settings.BurstSeconds);
        }
    }
}
