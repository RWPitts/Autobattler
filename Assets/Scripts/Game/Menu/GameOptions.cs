using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// The player's settings, shared by every scene: loaded from PlayerPrefs on first use, saved when the options screen
    /// closes, and applied at startup (the window before the first scene loads, the volumes when a scene's menus start).
    /// </summary>
    public static class GameOptions
    {
        private static readonly SettingsStore store = new SettingsStore(new PlayerPrefsStorage());
        private static GameSettings current;

        public static GameSettings Current => current ??= store.Load();

        /// <summary>Stores the settings and makes them permanent.</summary>
        public static void Save()
        {
            store.Save(Current);
        }

        /// <summary>Stores the settings without flushing them yet (a slider still moving).</summary>
        public static void Write()
        {
            store.Write(Current);
        }

        // Domain reload is off in this project, so the settings of an earlier play would otherwise stay.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyAtStartup()
        {
            current = null;
            DisplaySettingsApplier.Apply(Current);
        }
    }
}
