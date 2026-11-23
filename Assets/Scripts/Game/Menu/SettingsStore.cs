using System;

namespace Autobattler
{
    /// <summary>Reads and writes <see cref="GameSettings"/> through a storage. Anything missing or out of range reads as the default.</summary>
    public sealed class SettingsStore
    {
        public const string MASTER_KEY = "settings_master_volume";
        public const string SFX_KEY = "settings_sfx_volume";
        public const string WINDOW_MODE_KEY = "settings_window_mode";
        public const string WIDTH_KEY = "settings_width";
        public const string HEIGHT_KEY = "settings_height";

        private readonly ISettingsStorage storage;

        public SettingsStore(ISettingsStorage storage)
        {
            this.storage = storage ?? throw new ArgumentNullException(nameof(storage));
        }

        public GameSettings Load()
        {
            var settings = new GameSettings();
            if (storage.TryGetInt(MASTER_KEY, out int master))
            {
                settings.MasterVolume = master;
            }

            if (storage.TryGetInt(SFX_KEY, out int sfx))
            {
                settings.SfxVolume = sfx;
            }

            if (storage.TryGetInt(WINDOW_MODE_KEY, out int mode) && Enum.IsDefined(typeof(WindowMode), mode))
            {
                settings.WindowMode = (WindowMode)mode;
            }

            if (storage.TryGetInt(WIDTH_KEY, out int width) && storage.TryGetInt(HEIGHT_KEY, out int height))
            {
                var size = new ScreenSize(width, height);
                settings.Resolution = size.IsValid ? size : default;
            }

            return settings;
        }

        /// <summary>Stores every setting and makes it permanent.</summary>
        public void Save(GameSettings settings)
        {
            Write(settings);
            storage.Flush();
        }

        /// <summary>Stores every setting without making it permanent yet (for a slider that is still being dragged).</summary>
        public void Write(GameSettings settings)
        {
            storage.SetInt(MASTER_KEY, settings.MasterVolume);
            storage.SetInt(SFX_KEY, settings.SfxVolume);
            storage.SetInt(WINDOW_MODE_KEY, (int)settings.WindowMode);
            storage.SetInt(WIDTH_KEY, settings.Resolution.Width);
            storage.SetInt(HEIGHT_KEY, settings.Resolution.Height);
        }
    }
}
