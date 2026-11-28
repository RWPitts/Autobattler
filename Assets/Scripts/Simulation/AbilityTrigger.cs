namespace Autobattler.Simulation
{
    /// <summary>
    /// What else, besides full mana from fighting, fills a unit's mana so it casts at its next action. Mana from
    /// fighting always works too.
    /// </summary>
    public enum AbilityTrigger
    {
        /// <summary>Only full mana from fighting.</summary>
        FullMana,

        /// <summary>Once a fight, the first time a living enemy stands next to it (diagonals included).</summary>
        FirstEnemyAdjacent,

        /// <summary>Each time an enemy it has not had next to it before comes next to it.</summary>
        EachEnemyAdjacent
    }
}
