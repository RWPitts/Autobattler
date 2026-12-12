using System;
using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// How training looks: the copy flies into the unit it trains, which pulses in a flash, a ring and particles with a "+N XP"
    /// number. A rank-up adds a popping rank badge and the stats it gained, and does everything bigger; a rank-up that reaches a
    /// milestone of the unit's ladder is bigger again and names what it brings.
    /// </summary>
    [Serializable]
    public sealed class TrainFeedbackSettings
    {
        [Header("Fly")]
        [SerializeField, Min(0.05f), Tooltip("Real seconds the copy takes to fly into the unit it trains.")]
        private float pullSeconds = 0.3f;

        [Header("Burst")]
        [SerializeField, Min(0.01f), Tooltip("Real seconds the flash over the trained unit's place lasts.")]
        private float flashSeconds = 0.25f;

        [SerializeField, Tooltip("Colour of the flash, the ring, the particles and the XP number.")]
        private Color burstColor = new Color(1f, 0.827f, 0.431f, 1f);

        [SerializeField, Range(0f, 1f), Tooltip("How opaque the flash over the trained unit's place is at its start (the burst colour's own alpha is multiplied by this).")]
        private float flashAlpha = 0.8f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the ring takes to grow and fade.")]
        private float ringSeconds = 0.3f;

        [SerializeField, Min(1f), Tooltip("Size in pixels the ring starts at.")]
        private float ringStartSize = 40f;

        [SerializeField, Min(1f), Tooltip("Size in pixels the ring grows to. A rank-up uses the rank-up multiplier below.")]
        private float ringEndSize = 150f;

        [SerializeField, Min(1f), Tooltip("Pixel thickness of the ring's line.")]
        private float ringThickness = 6f;

        [SerializeField, Min(1), Tooltip("How many particles burst out of a training. A rank-up uses the rank-up multiplier below.")]
        private int particleCount = 10;

        [SerializeField, Min(0f), Tooltip("How fast the particles start, in pixels per second.")]
        private float particleSpeed = 380f;

        [SerializeField, Min(2f), Tooltip("Size of a particle in pixels.")]
        private float particleSize = 12f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds a particle lives. A rank-up uses the rank-up multiplier below.")]
        private float particleSeconds = 0.45f;

        [Header("XP number")]
        [SerializeField, Min(0.05f), Tooltip("Real seconds the \"+N XP\" number takes to rise and fade.")]
        private float floatSeconds = 0.9f;

        [SerializeField, Min(0f), Tooltip("How many pixels the \"+N XP\" number rises.")]
        private float floatRisePixels = 60f;

        [Header("Rank-up")]
        [SerializeField, Min(0.01f), Tooltip("Real seconds the rank badge takes to pop when a unit ranks up.")]
        private float rankPopSeconds = 0.35f;

        [SerializeField, Min(1f), Tooltip("How big the rank badge gets at the peak of its pop (1.8 is 80 percent bigger).")]
        private float rankPopOvershoot = 1.8f;

        [SerializeField, Min(1f), Tooltip("A rank-up's ring and particles are this many times bigger and more numerous than a training's.")]
        private float rankUpMultiplier = 1.6f;

        [SerializeField, Min(0f), Tooltip("Strength of the camera shake of a rank-up, in world units.")]
        private float rankUpShake = 0.04f;

        [SerializeField, Min(0f), Tooltip("Strength of the shake of the prep screen's UI on a rank-up, in pixels.")]
        private float rankUpUiShakePixels = 5f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the UI shake of a rank-up lasts.")]
        private float rankUpUiShakeSeconds = 0.2f;

        [Header("Level-up lines and milestones")]
        [SerializeField, Min(0.05f), Tooltip("Real seconds the lines of a level-up (XP, level, stats gained, milestone) take to rise and fade: longer than a plain training's, so they can be read.")]
        private float levelUpFloatSeconds = 1.8f;

        [SerializeField, Min(1f), Tooltip("Pixels between two of a level-up's lines.")]
        private float levelUpLineSpacing = 42f;

        [SerializeField, Tooltip("Colour of the line with the stats a level-up gained.")]
        private Color gainColor = new Color(0.55f, 1f, 0.6f, 1f);

        [SerializeField, Tooltip("Colour of the line naming what a milestone brings, and of its second ring and particles.")]
        private Color unlockColor = new Color(1f, 0.93f, 0.55f, 1f);

        [SerializeField, Min(0.01f), Tooltip("Real seconds the rank badge and the milestone line take to pop at a milestone.")]
        private float unlockPopSeconds = 0.55f;

        [SerializeField, Min(1f), Tooltip("How big the rank badge gets at the peak of a milestone's pop (a plain rank-up's is above).")]
        private float unlockPopOvershoot = 2.6f;

        [SerializeField, Min(1f), Tooltip("A milestone's ring and particles are this many times bigger and more numerous than a training's.")]
        private float unlockMultiplier = 2.4f;

        [SerializeField, Min(0f), Tooltip("Strength of the camera shake of a milestone, in world units.")]
        private float unlockShake = 0.08f;

        [SerializeField, Min(0f), Tooltip("Strength of the shake of the prep screen's UI on a milestone, in pixels.")]
        private float unlockUiShakePixels = 10f;

        public float LevelUpFloatSeconds => levelUpFloatSeconds;
        public float LevelUpLineSpacing => levelUpLineSpacing;
        public Color GainColor => gainColor;
        public Color UnlockColor => unlockColor;
        public float UnlockPopSeconds => unlockPopSeconds;
        public float UnlockPopOvershoot => unlockPopOvershoot;
        public float UnlockMultiplier => unlockMultiplier;
        public float UnlockShake => unlockShake;
        public float UnlockUiShakePixels => unlockUiShakePixels;
        public float PullSeconds => pullSeconds;
        public float FlashSeconds => flashSeconds;
        public Color BurstColor => burstColor;
        public float FlashAlpha => flashAlpha;
        public float RingSeconds => ringSeconds;
        public float RingStartSize => ringStartSize;
        public float RingEndSize => ringEndSize;
        public float RingThickness => ringThickness;
        public int ParticleCount => particleCount;
        public float ParticleSpeed => particleSpeed;
        public float ParticleSize => particleSize;
        public float ParticleSeconds => particleSeconds;
        public float FloatSeconds => floatSeconds;
        public float FloatRisePixels => floatRisePixels;
        public float RankPopSeconds => rankPopSeconds;
        public float RankPopOvershoot => rankPopOvershoot;
        public float RankUpMultiplier => rankUpMultiplier;
        public float RankUpShake => rankUpShake;
        public float RankUpUiShakePixels => rankUpUiShakePixels;
        public float RankUpUiShakeSeconds => rankUpUiShakeSeconds;
    }

    /// <summary>
    /// A training as the player sees it: the copy flies from its slot into the unit it trains (which has already got
    /// the XP on screen; a Training die has no copy, so the unit answers at once), and when it lands the unit pulses, a flash, a ring and particles go off, a chime plays and a
    /// "+N XP" number rises (a copy with bonus levels adds a "+N% training" line above it). A training that ranks the unit up also pops the rank badge, plays its own sound and
    /// shakes the screen, with a bigger burst, and stacks the level and the stats gained over the XP; at a milestone everything
    /// is bigger again, with a fanfare and the milestone's name on top.
    /// </summary>
    public sealed class TrainEffect
    {
        private const string BONUS_TEXT_CLASS = "float-text--small";
        private const string UNLOCK_TEXT_CLASS = "float-text--unlock";
        private const float BONUS_LINE_OFFSET = 0.7f;
        private const float SCREEN_MARGIN = 32f;

        private readonly PanelEffects effects;
        private readonly IUnitViews views;
        private readonly SoundPlayer sounds;
        private readonly ScreenShake shake;
        private readonly VisualElement shakeTarget;
        private readonly TrainFeedbackSettings settings;
        private readonly PanelFloatText floatText;
        private readonly PanelFloatText bonusText;
        private readonly PanelFloatText levelText;
        private readonly PanelFloatText levelSmallText;
        private readonly PanelFloatText unlockText;

        public TrainEffect(PanelEffects effects, IUnitViews views, SoundPlayer sounds, ScreenShake shake, VisualElement shakeTarget, TrainFeedbackSettings settings)
        {
            this.effects = effects;
            this.views = views;
            this.sounds = sounds;
            this.shake = shake;
            this.shakeTarget = shakeTarget;
            this.settings = settings;
            floatText = new PanelFloatText(effects, settings.FloatSeconds, settings.FloatRisePixels);
            bonusText = new PanelFloatText(effects, settings.FloatSeconds, settings.FloatRisePixels, modifierClass: BONUS_TEXT_CLASS);
            levelText = new PanelFloatText(effects, settings.LevelUpFloatSeconds, settings.FloatRisePixels);
            levelSmallText = new PanelFloatText(effects, settings.LevelUpFloatSeconds, settings.FloatRisePixels, modifierClass: BONUS_TEXT_CLASS);
            unlockText = new PanelFloatText(effects, settings.LevelUpFloatSeconds, settings.FloatRisePixels, modifierClass: UNLOCK_TEXT_CLASS);
        }

        /// <param name="training">What was trained.</param>
        /// <param name="unit">The trained unit, already with its new XP.</param>
        /// <param name="asset">The trained unit's data.</param>
        /// <param name="teamColor">The player's colour.</param>
        public void Play(TrainInfo training, OwnedUnit unit, UnitAsset asset, Color teamColor)
        {
            LevelUpSummary? levelUp = training.RankedUp
                ? LevelUpSummary.Of(asset.ToDefinition(), unit, training.RankBefore, training.RankAfter)
                : (LevelUpSummary?)null;
            Rect target = views.RectOf(training.Target);
            if (!training.HasCopy)
            {
                Arrive(training, target, levelUp);
                return;
            }

            Rect from = views.RectOf(training.Copy);
            VisualElement ghost = effects.Ghost(from, asset.PortraitSprite, asset.IconTint(teamColor));
            Vector2 offset = target.center - from.center;
            PanelTween.Run(
                ghost,
                settings.PullSeconds,
                progress =>
                {
                    Vector2 moved = offset * Easing.InQuad(progress);
                    ghost.style.translate = new Translate(moved.x, moved.y);
                },
                () => effects.Release(ghost));
            shakeTarget.schedule.Execute(() => Arrive(training, target, levelUp)).StartingIn((long)(settings.PullSeconds * 1000f));
        }

        private void Arrive(TrainInfo training, Rect target, LevelUpSummary? levelUp)
        {
            bool rankedUp = levelUp.HasValue;
            bool isMilestone = levelUp?.Unlock != null;
            float bigger = isMilestone ? settings.UnlockMultiplier : rankedUp ? settings.RankUpMultiplier : 1f;

            views.Squash(training.Target);
            Color flash = settings.BurstColor;
            flash.a *= settings.FlashAlpha;
            effects.Flash(target, flash, settings.FlashSeconds);
            Burst(target.center, settings.BurstColor, bigger);
            effects.Play(rankedUp ? EffectNames.RANK_UP : EffectNames.TRAIN, target.center, target.width);
            sounds.Play(rankedUp ? SoundCue.RankUp : SoundCue.Train);

            if (!rankedUp)
            {
                ShowTrainingLines(training, target.center);
                return;
            }

            ShowLevelUpLines(training, levelUp.Value, target.center);
            views.PopRank(
                training.Target,
                isMilestone ? settings.UnlockPopSeconds : settings.RankPopSeconds,
                isMilestone ? settings.UnlockPopOvershoot : settings.RankPopOvershoot);
            shake?.Shake(isMilestone ? settings.UnlockShake : settings.RankUpShake);
            PanelMotion.Shake(shakeTarget, settings.RankUpUiShakeSeconds, isMilestone ? settings.UnlockUiShakePixels : settings.RankUpUiShakePixels);
            if (isMilestone)
            {
                Burst(target.center, settings.UnlockColor, settings.RankUpMultiplier);
                sounds.Play(SoundCue.LevelUp);
            }
        }

        private void Burst(Vector2 center, Color color, float bigger)
        {
            effects.Ring(center, settings.RingStartSize, settings.RingEndSize * bigger, color, settings.RingSeconds * Mathf.Sqrt(bigger), settings.RingThickness);
            effects.Burst(center, color, Mathf.RoundToInt(settings.ParticleCount * bigger), settings.ParticleSpeed * Mathf.Sqrt(bigger), settings.ParticleSize, settings.ParticleSeconds * bigger);
        }

        private void ShowTrainingLines(TrainInfo training, Vector2 center)
        {
            floatText.Show(center, GameText.Format("train.xp_gained", training.XpGained), settings.BurstColor);
            if (training.CopyBonusLevels > 0)
            {
                bonusText.Show(center + new Vector2(0f, -settings.FloatRisePixels * BONUS_LINE_OFFSET), BonusText.Training(training.TrainingBonusPercent), settings.BurstColor);
            }
        }

        /// <summary>
        /// A level-up's lines, one above the other from the unit up: the XP (with the copy's bonus), the level, the stats gained
        /// and the milestone. They rise together, and start lower for a unit near the top of the screen.
        /// </summary>
        private void ShowLevelUpLines(TrainInfo training, LevelUpSummary levelUp, Vector2 center)
        {
            var lines = new List<(PanelFloatText Style, string Text, Color Color)>
            {
                (levelText, GameText.Format("train.xp_gained", training.XpGained), settings.BurstColor),
            };
            if (training.CopyBonusLevels > 0)
            {
                lines.Add((levelSmallText, BonusText.Training(training.TrainingBonusPercent), settings.BurstColor));
            }

            lines.Add((levelText, GameText.Format("rank.up", training.RankAfter), settings.BurstColor));
            string gain = levelUp.GainText(GameText.Get, " ");
            if (gain.Length > 0)
            {
                lines.Add((levelSmallText, gain, settings.GainColor));
            }

            string unlock = levelUp.UnlockText(GameText.Get);
            if (unlock != null)
            {
                lines.Add((unlockText, unlock, settings.UnlockColor));
            }

            float height = (lines.Count - 1) * settings.LevelUpLineSpacing + settings.FloatRisePixels;
            float bottom = Mathf.Max(center.y, SCREEN_MARGIN + height);
            for (int i = 0; i < lines.Count; i++)
            {
                Label label = lines[i].Style.Show(new Vector2(center.x, bottom - i * settings.LevelUpLineSpacing), lines[i].Text, lines[i].Color);
                if (lines[i].Style == unlockText)
                {
                    PanelMotion.Pop(label, settings.UnlockPopSeconds, settings.RankPopOvershoot);
                }
            }
        }
    }
}
