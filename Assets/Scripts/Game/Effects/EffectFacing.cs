namespace Autobattler
{
    /// <summary>How an effect's picture is turned toward the action it shows.</summary>
    public enum EffectFacing
    {
        /// <summary>Never turned: a burst, a ring or a loop over a unit.</summary>
        None,

        /// <summary>Mirrored when the action comes from the right, so a slash swings in from the attacker's side.</summary>
        MirrorToSide,

        /// <summary>Drawn pointing right, then mirrored and tilted to point where it goes: a stab or a bolt.</summary>
        AimAtTarget
    }
}
