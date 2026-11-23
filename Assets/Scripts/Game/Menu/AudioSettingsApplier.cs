using UnityEngine;
using UnityEngine.Audio;

namespace Autobattler
{
    /// <summary>Sets the audio mixer's exposed volume parameters from the settings. The sound effects go through the SFX group, which sits under Master.</summary>
    public static class AudioSettingsApplier
    {
        public const string MASTER_PARAMETER = "MasterVolume";
        public const string SFX_PARAMETER = "SfxVolume";

        public static void Apply(AudioMixer mixer, GameSettings settings)
        {
            if (mixer == null)
            {
                return;
            }

            SetVolume(mixer, MASTER_PARAMETER, settings.MasterVolume);
            SetVolume(mixer, SFX_PARAMETER, settings.SfxVolume);
        }

        private static void SetVolume(AudioMixer mixer, string parameter, int percent)
        {
            if (!mixer.SetFloat(parameter, VolumeCurve.ToDecibels(percent)))
            {
                Debug.LogWarning("The audio mixer has no exposed parameter named " + parameter + ".", mixer);
            }
        }
    }
}
