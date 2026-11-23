namespace Autobattler
{
    /// <summary>Where the battle screen goes once the player has dealt with a result or the Fallen step.</summary>
    public enum BattleNext
    {
        /// <summary>Back to prep in this scene (the next round, or the boss again).</summary>
        Prep,

        /// <summary>To the Fallen step in this scene: units died in a loss.</summary>
        Fallen,

        /// <summary>The mode left this scene for the map.</summary>
        Map,
    }
}
