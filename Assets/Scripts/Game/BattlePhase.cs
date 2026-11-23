namespace Autobattler
{
    /// <summary>Where the battle screen is: placing units (Prep), watching the fight (Fight), looking at its result (Result), or, in a run after a loss, choosing which fallen units to bring back (Fallen).</summary>
    public enum BattlePhase
    {
        Prep,
        Fight,
        Result,
        Fallen,
    }
}
