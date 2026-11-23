namespace Autobattler.Run
{
    /// <summary>Whether the run is still going. It ends Won with the boss's defeat and Lost when no unit is left or the player gives up.</summary>
    public enum RunStatus
    {
        InProgress,
        Won,
        Lost,
    }
}
