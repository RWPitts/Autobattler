namespace Autobattler.Run
{
    public enum EventEffectKind
    {
        /// <summary>Gold gained (positive) or paid (negative).</summary>
        Gold,

        /// <summary>Lives gained (positive, up to the maximum) or lost (negative).</summary>
        Lives,

        /// <summary>Party XP gained.</summary>
        Xp,

        /// <summary>A random unit of the run's classes, at the star level in the amount.</summary>
        RandomUnit,
    }
}
