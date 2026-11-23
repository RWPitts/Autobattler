using NUnit.Framework;
using UnityEngine;

namespace Autobattler.Tests
{
    /// <summary>The window mode mapping and which platforms show the window settings.</summary>
    public class MenuPlatformTests
    {
        [Test]
        public void EveryWindowModeSurvivesTheRoundTripThroughUnitysModes()
        {
            foreach (WindowMode mode in System.Enum.GetValues(typeof(WindowMode)))
            {
                Assert.That(DisplaySettingsApplier.FromUnity(DisplaySettingsApplier.ToUnity(mode)), Is.EqualTo(mode));
            }
        }

        [Test]
        public void BorderlessIsUnitysFullscreenWindow()
        {
            Assert.That(DisplaySettingsApplier.ToUnity(WindowMode.Borderless), Is.EqualTo(FullScreenMode.FullScreenWindow));
        }

        [Test]
        public void MaximizedWindowCountsAsBorderless()
        {
            Assert.That(DisplaySettingsApplier.FromUnity(FullScreenMode.MaximizedWindow), Is.EqualTo(WindowMode.Borderless));
        }

        [TestCase(RuntimePlatform.WindowsPlayer, true)]
        [TestCase(RuntimePlatform.LinuxPlayer, true)]
        [TestCase(RuntimePlatform.OSXPlayer, true)]
        [TestCase(RuntimePlatform.WindowsEditor, true)]
        [TestCase(RuntimePlatform.Android, false)]
        [TestCase(RuntimePlatform.IPhonePlayer, false)]
        [TestCase(RuntimePlatform.WebGLPlayer, false)]
        [TestCase(RuntimePlatform.Switch, false)]
        public void WindowSettingsShowOnDesktopOnly(RuntimePlatform platform, bool shown)
        {
            Assert.That(PlatformFeatures.IsDesktop(platform), Is.EqualTo(shown));
        }
    }
}
