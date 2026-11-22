using System.IO;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// The only way player-facing text reaches the screen: <c>GameText.Get("speed.2x")</c>. The text lives in
    /// StreamingAssets/Localization/Text.csv. The file is read with plain file access, which is fine on desktop;
    /// Android and WebGL would need UnityWebRequest.
    /// </summary>
    public static class GameText
    {
        private const string RELATIVE_PATH = "Localization/Text.csv";

        private static GameTextTable table;

        /// <summary>The language code to show text in, such as <c>en</c>.</summary>
        public static string Language { get; set; } = GameTextTable.FALLBACK_LANGUAGE;

        public static string Get(string key)
        {
            table ??= Load();
            return table.Get(key, Language);
        }

        /// <summary>Forgets the loaded table so the next <see cref="Get"/> reads the file again.</summary>
        public static void Reload()
        {
            table = null;
        }

        // Domain reload is off in this project, so a table loaded in an earlier play session would otherwise stay.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            table = null;
        }

        private static GameTextTable Load()
        {
            string path = Path.Combine(Application.streamingAssetsPath, RELATIVE_PATH);
            if (!File.Exists(path))
            {
                Debug.LogError("GameText: " + path + " is missing, so every text shows as #key.");
                return GameTextTable.Empty();
            }

            return GameTextTable.Parse(File.ReadAllText(path));
        }
    }
}
