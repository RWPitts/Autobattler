using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The options card (OptionsMenu.uxml): master and sound effect volume, and, on a desktop, the window mode and size.
    /// Every change is applied at once and written to the settings; closing the card saves them.
    /// </summary>
    public sealed class OptionsMenu : IMenuLayer
    {
        private const string SELECTED_CLASS = "menu-toggle--selected";

        private readonly MenuContext context;
        private readonly MenuFade card;
        private readonly GameSettings settings;
        private readonly AudioMixer mixer;
        private readonly SliderInt master;
        private readonly SliderInt sfx;
        private readonly VisualElement masterFill;
        private readonly VisualElement sfxFill;
        private readonly Label masterValue;
        private readonly Label sfxValue;
        private readonly Label resolutionValue;
        private readonly Button back;
        private readonly Dictionary<WindowMode, Button> modeButtons = new Dictionary<WindowMode, Button>();
        private ResolutionList resolutions;
        private int resolutionIndex;
        private WindowMode shownMode;
        private float lastTickTime;

        public OptionsMenu(VisualElement root, MenuContext context, GameSettings settings, AudioMixer mixer)
        {
            this.context = context;
            this.settings = settings;
            this.mixer = mixer;
            VisualElement cardElement = root.Q("options-card");
            card = new MenuFade(cardElement, context.Feedback, true);
            card.HideNow();
            cardElement.Q<Label>("options-title").text = GameText.Get("options.title");
            cardElement.Q<Label>("options-audio-title").text = GameText.Get("options.audio");
            cardElement.Q<Label>("options-display-title").text = GameText.Get("options.display");

            cardElement.Q<Label>("options-master-label").text = GameText.Get("options.master_volume");
            master = cardElement.Q<SliderInt>("options-master");
            masterFill = AddVolumeFill(master);
            masterValue = cardElement.Q<Label>("options-master-value");
            master.RegisterValueChangedCallback(evt => OnVolumeChanged(evt.newValue, true));

            cardElement.Q<Label>("options-sfx-label").text = GameText.Get("options.sfx_volume");
            sfx = cardElement.Q<SliderInt>("options-sfx");
            sfxFill = AddVolumeFill(sfx);
            sfxValue = cardElement.Q<Label>("options-sfx-value");
            sfx.RegisterValueChangedCallback(evt => OnVolumeChanged(evt.newValue, false));

            VisualElement display = cardElement.Q("options-display");
            display.style.display = PlatformFeatures.ShowsDisplayOptions ? DisplayStyle.Flex : DisplayStyle.None;
            cardElement.Q<Label>("options-mode-label").text = GameText.Get("options.window_mode");
            WireMode(cardElement, "options-mode-fullscreen", "options.window_mode.fullscreen", WindowMode.Fullscreen);
            WireMode(cardElement, "options-mode-borderless", "options.window_mode.borderless", WindowMode.Borderless);
            WireMode(cardElement, "options-mode-windowed", "options.window_mode.windowed", WindowMode.Windowed);

            cardElement.Q<Label>("options-resolution-label").text = GameText.Get("options.resolution");
            resolutionValue = cardElement.Q<Label>("options-resolution-value");
            context.Wire(cardElement.Q<Button>("options-resolution-down"), "options.step_down", () => StepResolution(-1));
            context.Wire(cardElement.Q<Button>("options-resolution-up"), "options.step_up", () => StepResolution(1));

            back = cardElement.Q<Button>("options-back");
            context.Wire(back, "options.back", Close, false);
        }

        /// <summary>Raised when the card closes, so the pause menu under it can come back.</summary>
        public event Action OnClosed;

        public bool IsOpen { get; private set; }

        public void Open()
        {
            if (IsOpen)
            {
                return;
            }

            IsOpen = true;
            ShowSettings();
            context.Play(SoundCue.MenuOpen);
            context.Backdrop.Acquire();
            card.Show();
            context.Layers.Opened(this);
            MenuContext.FocusLater(back);
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            GameOptions.Save();
            context.Play(SoundCue.MenuClose);
            context.Backdrop.Release();
            card.Hide();
            context.Layers.Closed(this);
            OnClosed?.Invoke();
        }

        /// <summary>Puts the saved settings (or, for the display, what the screen is doing now) on the controls.</summary>
        private void ShowSettings()
        {
            master.SetValueWithoutNotify(settings.MasterVolume);
            sfx.SetValueWithoutNotify(settings.SfxVolume);
            ShowVolumes();
            if (PlatformFeatures.ShowsDisplayOptions)
            {
                ShowDisplay();
            }
        }

        private void ShowVolumes()
        {
            masterValue.text = GameText.Format("options.volume_value", settings.MasterVolume);
            sfxValue.text = GameText.Format("options.volume_value", settings.SfxVolume);
            masterFill.style.width = Length.Percent(settings.MasterVolume);
            sfxFill.style.width = Length.Percent(settings.SfxVolume);
        }

        private static VisualElement AddVolumeFill(SliderInt slider)
        {
            var fill = new VisualElement { pickingMode = PickingMode.Ignore };
            fill.AddToClassList("options-slider-fill");
            slider.Q(className: "unity-base-slider__tracker").Add(fill);
            return fill;
        }

        private void ShowDisplay()
        {
            shownMode = settings.HasDisplayChoice ? settings.WindowMode : DisplaySettingsApplier.FromUnity(Screen.fullScreenMode);
            var current = settings.HasDisplayChoice ? settings.Resolution : new ScreenSize(Screen.width, Screen.height);
            var available = new List<ScreenSize>();
            foreach (Resolution resolution in Screen.resolutions)
            {
                available.Add(new ScreenSize(resolution.width, resolution.height));
            }

            resolutions = new ResolutionList(available, current);
            resolutionIndex = Mathf.Max(resolutions.IndexOf(current), 0);
            resolutionValue.text = ResolutionText(resolutions[resolutionIndex]);
            ShowSelectedMode();
        }

        private void ShowSelectedMode()
        {
            foreach (KeyValuePair<WindowMode, Button> pair in modeButtons)
            {
                pair.Value.EnableInClassList(SELECTED_CLASS, pair.Key == shownMode);
            }
        }

        private void OnVolumeChanged(int value, bool isMaster)
        {
            if (isMaster)
            {
                settings.MasterVolume = value;
            }
            else
            {
                settings.SfxVolume = value;
            }

            AudioSettingsApplier.Apply(mixer, settings);
            ShowVolumes();
            GameOptions.Write();
            PlayTick();
        }

        /// <summary>A short tick while a slider moves, so the new level can be heard (it goes through the sound effects group, which the sliders control).</summary>
        private void PlayTick()
        {
            if (Time.realtimeSinceStartup - lastTickTime < context.Feedback.SliderTickSeconds)
            {
                return;
            }

            lastTickTime = Time.realtimeSinceStartup;
            context.Play(SoundCue.MenuClick);
        }

        private void WireMode(VisualElement cardElement, string buttonName, string textKey, WindowMode mode)
        {
            Button button = cardElement.Q<Button>(buttonName);
            modeButtons[mode] = button;
            context.Wire(button, textKey, () => ChooseDisplay(mode, resolutionIndex));
        }

        private void StepResolution(int step)
        {
            if (resolutions == null)
            {
                return;
            }

            ChooseDisplay(shownMode, Mathf.Clamp(resolutionIndex + step, 0, resolutions.Count - 1));
        }

        /// <summary>The player chose a window mode or size: remember both, apply them and show them.</summary>
        private void ChooseDisplay(WindowMode mode, int index)
        {
            if (resolutions == null)
            {
                return;
            }

            resolutionIndex = index;
            shownMode = mode;
            settings.WindowMode = mode;
            settings.Resolution = resolutions[index];
            DisplaySettingsApplier.Apply(settings);
            GameOptions.Save();
            resolutionValue.text = ResolutionText(settings.Resolution);
            ShowSelectedMode();
        }

        private static string ResolutionText(ScreenSize size)
        {
            return GameText.Format("options.resolution_value", size.Width, size.Height);
        }
    }
}
