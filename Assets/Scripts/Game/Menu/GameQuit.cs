using UnityEngine;

namespace Autobattler
{
    /// <summary>Leaves the game: closes the application, or stops Play mode in the editor.</summary>
    public static class GameQuit
    {
        public static void Now()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
