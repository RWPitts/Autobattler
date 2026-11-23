using System.Collections.Generic;
using NUnit.Framework;

namespace Autobattler.Tests
{
    /// <summary>The settings round-trip through a storage, and anything missing or out of range reads as the default.</summary>
    public class SettingsStoreTests
    {
        private MemoryStorage storage;
        private SettingsStore store;

        [SetUp]
        public void MakeAnEmptyStore()
        {
            storage = new MemoryStorage();
            store = new SettingsStore(storage);
        }

        [Test]
        public void NothingSavedReadsAsTheDefaults()
        {
            GameSettings settings = store.Load();

            Assert.That(settings.MasterVolume, Is.EqualTo(GameSettings.DEFAULT_VOLUME));
            Assert.That(settings.SfxVolume, Is.EqualTo(GameSettings.DEFAULT_VOLUME));
            Assert.That(settings.WindowMode, Is.EqualTo(WindowMode.Fullscreen));
            Assert.That(settings.HasDisplayChoice, Is.False);
        }

        [Test]
        public void SettingsComeBackAsTheyWereSaved()
        {
            var settings = new GameSettings
            {
                MasterVolume = 35,
                SfxVolume = 70,
                WindowMode = WindowMode.Borderless,
                Resolution = new ScreenSize(1600, 900),
            };

            store.Save(settings);
            GameSettings loaded = store.Load();

            Assert.That(loaded.MasterVolume, Is.EqualTo(35));
            Assert.That(loaded.SfxVolume, Is.EqualTo(70));
            Assert.That(loaded.WindowMode, Is.EqualTo(WindowMode.Borderless));
            Assert.That(loaded.Resolution, Is.EqualTo(new ScreenSize(1600, 900)));
            Assert.That(loaded.HasDisplayChoice, Is.True);
        }

        [Test]
        public void SavingMakesTheValuesPermanentButWritingDoesNot()
        {
            var settings = new GameSettings { MasterVolume = 10 };

            store.Write(settings);
            Assert.That(storage.FlushCount, Is.EqualTo(0));

            store.Save(settings);
            Assert.That(storage.FlushCount, Is.EqualTo(1));
        }

        [Test]
        public void AVolumeOutsideTheSliderIsClamped()
        {
            storage.SetInt(SettingsStore.MASTER_KEY, 900);
            storage.SetInt(SettingsStore.SFX_KEY, -4);

            GameSettings settings = store.Load();

            Assert.That(settings.MasterVolume, Is.EqualTo(100));
            Assert.That(settings.SfxVolume, Is.EqualTo(0));
        }

        [Test]
        public void AWindowModeThatDoesNotExistReadsAsTheDefault()
        {
            storage.SetInt(SettingsStore.WINDOW_MODE_KEY, 99);

            Assert.That(store.Load().WindowMode, Is.EqualTo(WindowMode.Fullscreen));
        }

        [Test]
        public void ASizeWithOnlyOneSideOrNoSizeAtAllCountsAsNoChoice()
        {
            storage.SetInt(SettingsStore.WIDTH_KEY, 1920);
            Assert.That(store.Load().HasDisplayChoice, Is.False);

            storage.SetInt(SettingsStore.HEIGHT_KEY, 0);
            Assert.That(store.Load().HasDisplayChoice, Is.False);
        }

        [Test]
        public void TheSettingsClampTheirVolumesWhenSet()
        {
            var settings = new GameSettings { MasterVolume = 400, SfxVolume = -20 };

            Assert.That(settings.MasterVolume, Is.EqualTo(100));
            Assert.That(settings.SfxVolume, Is.EqualTo(0));
        }

        private sealed class MemoryStorage : ISettingsStorage
        {
            private readonly Dictionary<string, int> values = new Dictionary<string, int>();

            public int FlushCount { get; private set; }

            public bool TryGetInt(string key, out int value)
            {
                return values.TryGetValue(key, out value);
            }

            public void SetInt(string key, int value)
            {
                values[key] = value;
            }

            public void Flush()
            {
                FlushCount++;
            }
        }
    }
}
