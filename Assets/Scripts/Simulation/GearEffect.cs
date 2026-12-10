namespace Autobattler.Simulation
{
    /// <summary>What an ability gear piece does when it fires. Assets store the number: add new values at the end only.</summary>
    public enum GearEffect
    {
        /// <summary>The target loses Amount mana.</summary>
        DrainTargetMana,

        /// <summary>The wearer gets a shield of Amount, scaled by its rank.</summary>
        ShieldSelf,

        /// <summary>The nearest living ally gains Amount mana.</summary>
        NearestAllyGainsMana,

        /// <summary>The target is hexed for Ticks.</summary>
        HexTarget,

        /// <summary>The wearer gains half its mana bar.</summary>
        GainHalfMana,

        /// <summary>The wearer gets a shield of Amount, scaled by its rank, and gains Mana mana.</summary>
        ShieldAndManaSelf,

        /// <summary>The wearer's mana fills.</summary>
        FillMana,

        /// <summary>The target is withered for Ticks: it receives half healing.</summary>
        WitherTarget,

        /// <summary>The target is pushed one row away from the wearer's side, if that cell is on the board and empty (a charging unit stays).</summary>
        PushTarget,

        /// <summary>
        /// An arc jumps from the target to the nearest other living enemy within <see cref="SimulationRules.ARC_RANGE"/> cells
        /// (ties to the lowest id), which takes Amount magic damage, scaled by the wearer's rank, as a normal hit.
        /// </summary>
        ArcFromTarget,

        /// <summary>Every living enemy next to the wearer burns: magic damage of Amount, scaled by the wearer's rank, each pulse.</summary>
        BurnAdjacentEnemies,

        /// <summary>Every living ally in the wearer's column, the wearer included, is hasted for Ticks.</summary>
        HasteLane,

        /// <summary>
        /// The nearest other living enemy within 1 cell of the target (ties to the lowest id) takes Amount percent of the damage
        /// of the hit that set the piece off, of the same damage type. It is not a hit (see <see cref="PendingEffects.AddSplash"/>).
        /// </summary>
        SplashNearTarget
    }
}
