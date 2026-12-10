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
        Quickening
    }
}
