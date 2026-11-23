using UnityEngine;

namespace Autobattler
{
    /// <summary>Puts the chosen window mode and size on the screen. Does nothing off desktop, before the player chose anything, or in the editor (its Game view is not a window).</summary>
    public static class DisplaySettingsApplier
    {
        public static FullScreenMode ToUnity(WindowMode mode)
        {
            switch (mode)
            {
                case WindowMode.Fullscreen:
                    return FullScreenMode.ExclusiveFullScreen;
                case WindowMode.Borderless:
                    return FullScreenMode.FullScreenWindow;
                default:
                    return FullScreenMode.Windowed;
            }
        }

        public static WindowMode FromUnity(FullScreenMode mode)
        {
            switch (mode)
            {
                case FullScreenMode.ExclusiveFullScreen:
                    return WindowMode.Fullscreen;
                case FullScreenMode.Windowed:
                    return WindowMode.Windowed;
                default:
                    return WindowMode.Borderless;
            }
        }

        public static void Apply(GameSettings settings)
        {
#if !UNITY_EDITOR
            if (!PlatformFeatures.ShowsDisplayOptions || !settings.HasDisplayChoice)
            {
                return;
            }

            FullScreenMode mode = ToUnity(settings.WindowMode);
            if (Screen.width == settings.Resolution.Width && Screen.height == settings.Resolution.Height && Screen.fullScreenMode == mode)
            {
                return;
            }

            Screen.SetResolution(settings.Resolution.Width, settings.Resolution.Height, mode);
#endif
        }
    }
}
