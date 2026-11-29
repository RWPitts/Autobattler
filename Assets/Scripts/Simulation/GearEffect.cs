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
        FillMana
    }
}
