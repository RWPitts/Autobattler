using UnityEngine;

namespace Autobattler
{
    /// <summary>What this platform lets the menus offer: window settings only on a desktop standalone build (and in the desktop editor, so they can be seen), Quit everywhere but the web.</summary>
    public static class PlatformFeatures
    {
        public static bool ShowsDisplayOptions => IsDesktop(Application.platform);

        public static bool CanQuit => Application.platform != RuntimePlatform.WebGLPlayer;

        public static bool IsDesktop(RuntimePlatform platform)
        {
            switch (platform)
            {
                case RuntimePlatform.WindowsPlayer:
                case RuntimePlatform.OSXPlayer:
                case RuntimePlatform.LinuxPlayer:
                case RuntimePlatform.WindowsEditor:
                case RuntimePlatform.OSXEditor:
                case RuntimePlatform.LinuxEditor:
                    return true;
                default:
                    return false;
            }
        }
    }
}
