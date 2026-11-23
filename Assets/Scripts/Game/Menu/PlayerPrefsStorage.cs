using UnityEngine;

namespace Autobattler
{
    /// <summary>The settings in Unity's PlayerPrefs (the registry on Windows).</summary>
    public sealed class PlayerPrefsStorage : ISettingsStorage
    {
        public bool TryGetInt(string key, out int value)
        {
            value = 0;
            if (!PlayerPrefs.HasKey(key))
            {
                return false;
            }

            value = PlayerPrefs.GetInt(key);
            return true;
        }

        public void SetInt(string key, int value)
        {
            PlayerPrefs.SetInt(key, value);
        }

        public void Flush()
        {
            PlayerPrefs.Save();
        }
    }
}
