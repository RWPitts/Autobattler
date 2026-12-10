namespace Autobattler.Simulation
{
    /// <summary>
    /// An extra rule a promoted move carries on top of its effects. New values go at the end: unit assets store the
    /// number.
    /// </summary>
    public enum AbilityRider
    {
        /// <summary>No extra rule.</summary>
        None,

        /// <summary>When a shield the caster gave breaks, the enemy that broke it is stunned for the rider's amount in ticks.</summary>
        ShieldBreakStun,

        /// <summary>Every living ally the move heals attacks faster for a while (see <see cref="SimulationRules.QUICKENING_HASTE_TICKS"/>).</summary>
        Quickening,

        /// <summary>An ally holding a shield the caster gave is immune to the rider's amount, an <see cref="Immunity"/> set (Steadfast Line).</summary>
        ShieldImmunity,

        /// <summary>An ally holding a shield the caster gave has Thorns: the Druid thornbush's, at the caster's rank (Spear Wall).</summary>
        ShieldThorns,

        /// <summary>The first enemy to hit an ally holding a shield the caster gave is Charmed for the rider's amount in ticks, once per shield (Blinding Light).</summary>
        ShieldCharm,

        /// <summary>Every ally the caster shields is cleansed (see <see cref="Cleanse"/>) (Cleansing Halo).</summary>
        ShieldCleanse,

        /// <summary>A move heal's overhealing also hits the enemy nearest the healed ally as magic damage (Smite).</summary>
        OverhealSmite,

        /// <summary>Every living ally the move heals can't drop below 1 HP for the rider's amount in ticks (Hold On).</summary>
        HoldOn
    }
}
