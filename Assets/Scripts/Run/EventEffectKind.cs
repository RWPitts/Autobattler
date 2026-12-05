namespace Autobattler.Run
{
    public enum EventEffectKind
    {
        /// <summary>Gold gained (positive) or paid (negative).</summary>
        Gold,

        /// <summary>Hearts gained (positive) or paid (negative).</summary>
        Hearts,

        /// <summary>Party XP gained.</summary>
        Xp,

        /// <summary>A random unit of the run's classes, at the rank in the amount.</summary>
        RandomUnit,

        /// <summary>A random normal piece of gear, into the Armory.</summary>
        RandomGear,

        /// <summary>A special face of the kind in the amount (a <see cref="FaceKind"/> number), placed on the dice at once.</summary>
        Face,
    }
}
