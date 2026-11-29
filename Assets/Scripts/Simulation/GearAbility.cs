namespace Autobattler.Simulation
{
    /// <summary>
    /// What an ability gear piece adds on top of the wearer's move: one trigger and one effect. It never reshapes the
    /// move, and the wearer's move power does not raise its numbers.
    /// </summary>
    public sealed class GearAbility
    {
        public GearAbility(GearTrigger trigger, GearEffect effect, int amount = 0, int mana = 0, int ticks = 0)
        {
            Trigger = trigger;
            Effect = effect;
            Amount = amount;
            Mana = mana;
            Ticks = ticks;
        }

        public GearTrigger Trigger { get; }
        public GearEffect Effect { get; }

        /// <summary>
        /// The shield, the arc's damage or the burn's damage per pulse (rank 1, scaled by the wearer's rank), or the flat mana the
        /// effect gives or drains.
        /// </summary>
        public int Amount { get; }

        /// <summary>The flat mana <see cref="GearEffect.ShieldAndManaSelf"/> gives; unused by the other effects.</summary>
        public int Mana { get; }

        /// <summary>How long <see cref="GearEffect.HexTarget"/> hexes, <see cref="GearEffect.WitherTarget"/> withers and <see cref="GearEffect.HasteLane"/> hastes; unused by the other effects.</summary>
        public int Ticks { get; }
    }
}
