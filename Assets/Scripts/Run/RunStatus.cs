namespace Autobattler.Run
{
    /// <summary>Whether the run is still going. It ends Won with the boss's defeat and Lost at 0 lives.</summary>
    public enum RunStatus
    {
        InProgress,
        Won,
        Lost,
    }
}
