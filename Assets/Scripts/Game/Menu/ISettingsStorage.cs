namespace Autobattler
{
    /// <summary>Where the settings are kept between sessions: whole numbers under names. The game uses PlayerPrefs; tests use a dictionary.</summary>
    public interface ISettingsStorage
    {
        bool TryGetInt(string key, out int value);

        void SetInt(string key, int value);

        /// <summary>Makes what was set so far permanent.</summary>
        void Flush();
    }
}
