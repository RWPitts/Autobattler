using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// What the player chose on the options screen: two volumes (0 to 100), the window mode and the window size. The size
    /// stays unset until the player touches a display setting, so a game that was never configured keeps the screen it started on.
    /// </summary>
    public sealed class GameSettings
    {
        public const int DEFAULT_VOLUME = 100;

        private int masterVolume = DEFAULT_VOLUME;
        private int sfxVolume = DEFAULT_VOLUME;

        public int MasterVolume
        {
            get => masterVolume;
            set => masterVolume = Mathf.Clamp(value, 0, VolumeCurve.MAX_PERCENT);
        }

        public int SfxVolume
        {
            get => sfxVolume;
            set => sfxVolume = Mathf.Clamp(value, 0, VolumeCurve.MAX_PERCENT);
        }

        public WindowMode WindowMode { get; set; } = WindowMode.Fullscreen;

        /// <summary>The window size the player picked; not valid (see <see cref="ScreenSize.IsValid"/>) until a display setting was changed.</summary>
        public ScreenSize Resolution { get; set; }

        /// <summary>Whether the player has chosen display settings that should be applied at startup.</summary>
        public bool HasDisplayChoice => Resolution.IsValid;
    }
}
