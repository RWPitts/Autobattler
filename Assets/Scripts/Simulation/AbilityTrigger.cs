namespace Autobattler.Simulation
{
    /// <summary>
    /// What else, besides full mana from fighting, fills a unit's mana so it casts at its next action. Mana from
    /// fighting always works too. New values go at the end: unit assets store the number.
    /// </summary>
    public enum AbilityTrigger
    {
        /// <summary>Only full mana from fighting.</summary>
        FullMana,

        /// <summary>Once a fight, the first time a living enemy stands next to it (diagonals included).</summary>
        FirstEnemyAdjacent,

        /// <summary>Each time an enemy it has not had next to it before comes next to it.</summary>
        EachEnemyAdjacent,

        /// <summary>Mana starts full, so it casts at its first action of the fight.</summary>
        FightStart,

        /// <summary>Each time an ally falls.</summary>
        AllyFalls,

        /// <summary>Each time an ally that stood next to it (diagonals included) falls.</summary>
        AdjacentAllyFalls,

        /// <summary>Each time an enemy first stands in its team's back row (see <see cref="BackRowWatch"/>).</summary>
        EnemyReachesBackRow,

        /// <summary>Once a fight, the first time its HP drops below half.</summary>
        FirstBelowHalfHp
    }
}
