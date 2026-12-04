namespace Autobattler.Run
{
    /// <summary>Why a piece of gear does nothing on a unit, or <see cref="None"/> when it does something.</summary>
    public enum GearNoEffect
    {
        None,

        /// <summary>The unit's move is a passive: it has no mana to fill and never casts.</summary>
        PassiveMove,

        /// <summary>The unit's move has no damage, healing, shield or poison amount for move power to raise.</summary>
        MoveHasNoAmount
    }
}
