using UnityEngine;
using UnityEngine.SceneManagement;

namespace Autobattler
{
    /// <summary>The Battle scene's side of the menus: the pause menu opens at any phase, and pausing stops the fight's clock. Leaving goes to the Map scene, whose start screen is shown when no run is active.</summary>
    public sealed class BattleMenuHost : MonoBehaviour, IGameMenuHost
    {
        [SerializeField, Tooltip("The pause menu and options of this scene.")]
        private GameMenus menus;

        [SerializeField, Tooltip("The battle flow, which knows whether a run is being played.")]
        private BattleFlow flow;

        [SerializeField, Tooltip("The fight playback that a pause stops.")]
        private BattlePlayback playback;

        bool IGameMenuHost.CanPause => true;

        bool IGameMenuHost.HasRun => flow.IsRun;

        void IGameMenuHost.PauseChanged(bool isPaused)
        {
            playback.SetPaused(isPaused);
        }

        void IGameMenuHost.AbandonRun()
        {
            RunSession.Current?.Abandon();
            SceneManager.LoadScene(SceneNames.MAP);
        }

        void IGameMenuHost.QuitToStart()
        {
            RunSession.Current?.Leave();
            SceneManager.LoadScene(SceneNames.MAP);
        }

        private void Start()
        {
            menus.Attach(this);
        }
    }
}
