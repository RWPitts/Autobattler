namespace Autobattler.Simulation
{
    /// <summary>The stat a gear buff raises. Each says whether its amount is a percent or a flat number.</summary>
    public enum GearStat
    {
        /// <summary>Percent more attack damage.</summary>
        AttackDamage,

        /// <summary>Percent more attacks: the attack interval is divided by (100 + amount) / 100.</summary>
        AttackSpeed,

        /// <summary>Crits this many attacks sooner (see <see cref="SimulationRules.NEVER_CRIT_BASE"/>).</summary>
        CritSooner,

        /// <summary>Percent more max HP.</summary>
        MaxHp,

        /// <summary>Flat armor.</summary>
        Armor,

        /// <summary>Flat magic resist.</summary>
        MagicResist,

        /// <summary>Percent more ability damage, healing, shields and poison, and Thorns and Death Ward amounts.</summary>
        MovePower,

        /// <summary>Flat mana at the start of the fight.</summary>
        StartingMana,

        /// <summary>Heals this percent of the damage the unit deals.</summary>
        Lifesteal
    }
}
