using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>How the party level-up is celebrated.</summary>
    [Serializable]
    public sealed class LevelUpSettings
    {
        [SerializeField, Min(0.1f), Tooltip("Real seconds the \"Level up!\" text stays on screen, from pop to fade-out.")]
        private float popupSeconds = 0.9f;

        [SerializeField, Min(1f), Tooltip("How big the text gets at the peak of its pop (1.3 is 30 percent bigger).")]
        private float popupOvershoot = 1.3f;

        [SerializeField, Min(0f), Tooltip("How far, in pixels, the text drifts upward while it shows.")]
        private float popupRisePixels = 40f;

        [SerializeField, Tooltip("Colour of the \"Level up!\" text.")]
        private Color popupColor = new Color(1f, 0.827f, 0.431f, 1f);

        [SerializeField, Min(0f), Tooltip("Real seconds after the level-up before the units counter and level chip pulse (the XP bar fills first).")]
        private float pulseDelaySeconds = 0.25f;

        [SerializeField, Min(1f), Tooltip("How much bigger the units counter and the level chip swell (1.25 is 25 percent).")]
        private float pulseScale = 1.25f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the swell of the units counter and the level chip lasts.")]
        private float pulseSeconds = 0.3f;

        public float PopupSeconds => popupSeconds;
        public float PopupOvershoot => popupOvershoot;
        public float PopupRisePixels => popupRisePixels;
        public Color PopupColor => popupColor;
        public float PulseDelaySeconds => pulseDelaySeconds;
        public float PulseScale => pulseScale;
        public float PulseSeconds => pulseSeconds;
    }

    /// <summary>A level-up: the XP bar fills and flashes, "Level up!" pops on the screen, a chime plays and the units counter pulses.</summary>
    public sealed class LevelUpEffect
    {
        private const float POP_SHARE = 0.25f;
        private const float FADE_START = 0.7f;

        private readonly Label popup;
        private readonly XpBar xpBar;
        private readonly VisualElement unitsChip;
        private readonly VisualElement levelChip;
        private readonly SoundPlayer sounds;
        private readonly LevelUpSettings settings;
        private IVisualElementScheduledItem popping;

        public LevelUpEffect(Label popup, XpBar xpBar, VisualElement unitsChip, VisualElement levelChip, SoundPlayer sounds, LevelUpSettings settings)
        {
            this.popup = popup;
            this.xpBar = xpBar;
            this.unitsChip = unitsChip;
            this.levelChip = levelChip;
            this.sounds = sounds;
            this.settings = settings;
        }

        public void Play()
        {
            xpBar.PlayLevelUp();
            sounds.Play(SoundCue.LevelUp);
            ShowPopup();
            unitsChip.schedule.Execute(() =>
            {
                PanelMotion.Pulse(unitsChip, settings.PulseSeconds, settings.PulseScale);
                PanelMotion.Pulse(levelChip, settings.PulseSeconds, settings.PulseScale);
            }).StartingIn((long)(settings.PulseDelaySeconds * 1000f));
        }

        private void ShowPopup()
        {
            popping?.Pause();
            popup.text = GameText.Get("prep.level_up");
            popup.style.color = settings.PopupColor;
            popup.style.display = DisplayStyle.Flex;
            popping = PanelTween.Run(
                popup,
                settings.PopupSeconds,
                progress =>
                {
                    float size = progress < POP_SHARE ? Easing.Pop(progress / POP_SHARE, settings.PopupOvershoot) : 1f;
                    popup.style.scale = new Scale(Vector3.one * size);
                    popup.style.translate = new Translate(0f, -settings.PopupRisePixels * progress);
                    popup.style.opacity = progress < FADE_START ? 1f : 1f - (progress - FADE_START) / (1f - FADE_START);
                },
                () =>
                {
                    popup.style.display = DisplayStyle.None;
                    popup.style.scale = StyleKeyword.Null;
                    popup.style.translate = StyleKeyword.Null;
                });
        }
    }
}
