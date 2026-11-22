namespace Autobattler.Run
{
    /// <summary>What a map stop is. Fights, elites and the boss each have an enemy group; an event stop has an event.</summary>
    public enum StopType
    {
        Fight,
        Elite,
        Merchant,
        Event,
        Camp,
        Boss,
    }
}
