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

        /// <summary>The blacksmith: combines and sacrifices gear, as often as the player likes (floors 4 to 12, 1 or 2 per map).</summary>
        Blacksmith,
    }
}
