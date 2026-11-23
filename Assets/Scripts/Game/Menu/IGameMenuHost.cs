namespace Autobattler
{
    /// <summary>What a scene tells the menus about itself, and what it does when the pause menu asks it to leave. The Map scene and the Battle scene each implement it.</summary>
    public interface IGameMenuHost
    {
        /// <summary>Whether Esc may open the pause menu now (not on the start screen or an end screen).</summary>
        bool CanPause { get; }

        /// <summary>Whether a run is active, so the pause menu offers Abandon run.</summary>
        bool HasRun { get; }

        /// <summary>The pause menu opened or closed: the Battle scene stops and restarts the fight's clock.</summary>
        void PauseChanged(bool isPaused);

        /// <summary>Ends the run as a defeat, deletes its save and goes to the start screen.</summary>
        void AbandonRun();

        /// <summary>Goes to the start screen; the run stays saved.</summary>
        void QuitToStart();
    }
}
