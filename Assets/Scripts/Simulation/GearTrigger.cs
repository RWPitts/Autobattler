namespace Autobattler.Simulation
{
    /// <summary>When an ability gear piece fires. Assets store the number: add new values at the end only.</summary>
    public enum GearTrigger
    {
        /// <summary>The wearer's move fires: it casts its ability, or its passive acts (a Guard guards, Thorns hit back, a charge ends...).</summary>
        MoveFires,

        /// <summary>The wearer lands a killing blow.</summary>
        LandsKill,

        /// <summary>An ally that stood next to the wearer falls.</summary>
        AdjacentAllyFalls,

        /// <summary>The wearer drops below half its max HP; once a fight.</summary>
        FirstBelowHalfHp,

        /// <summary>The wearer gets a shield, from any giver (itself included).</summary>
        GainsShield,

        /// <summary>The fight starts; once a fight, landing with tick 0's effects.</summary>
        FightStart,

        /// <summary>The wearer lands a crit (a Rogue's first-attack crit included); the piece's target is the unit it hit.</summary>
        LandsCrit
    }
}
