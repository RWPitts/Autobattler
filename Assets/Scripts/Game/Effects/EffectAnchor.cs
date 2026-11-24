namespace Autobattler
{
    /// <summary>Where a one-shot effect is drawn.</summary>
    public enum EffectAnchor
    {
        /// <summary>On the place the action lands: a hit, an explosion, a burst over a unit.</summary>
        Target,

        /// <summary>On the unit that acts, moved toward the place it acts on: a swing or a thrust that starts at the attacker.</summary>
        Source
    }
}
