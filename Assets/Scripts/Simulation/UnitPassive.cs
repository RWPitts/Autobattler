namespace Autobattler.Simulation
{
    /// <summary>A rule a unit carries all fight long, with no mana and no cast.</summary>
    public enum UnitPassive
    {
        None,

        /// <summary>Its basic attacks deal double damage when the target is attacking some other unit.</summary>
        Backstab,

        /// <summary>While alive, takes half of every hit aimed at the nearest ally behind it in its lane.</summary>
        Guard,

        /// <summary>Once a fight, the first ally on its team (itself included) that would fall survives at 1 HP and is healed.</summary>
        DeathWard,

        /// <summary>A melee attacker takes damage every time its basic attack hits this unit.</summary>
        Thorns,

        /// <summary>Below half HP, attacks twice as fast and heals for a quarter of its basic-attack damage.</summary>
        Rage,

        /// <summary>Each basic attack goes to the enemy with the fewest HP in range, and deals double damage to a target below 30% of its max HP.</summary>
        Deadeye,

        /// <summary>Once a fight, the first tick an enemy is next to it, every enemy next to it is frozen.</summary>
        RimBurst,

        /// <summary>At the start of the fight, charges down the nearest edge lane, then fights as normal.</summary>
        Flank,

        /// <summary>Every killing blow it lands (a basic attack or a cast) steals gold; only a player's Cutpurse pays out.</summary>
        Pickpocket
    }
}
