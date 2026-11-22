using System;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>One thing an event choice does. Build one with <see cref="Gold"/>, <see cref="Lives"/>, <see cref="Xp"/> or <see cref="RandomUnit"/>.</summary>
    public readonly struct EventEffect
    {
        private EventEffect(EventEffectKind kind, int amount)
        {
            Kind = kind;
            Amount = amount;
        }

        public EventEffectKind Kind { get; }

        /// <summary>Gold or lives (signed), XP, or the star level of the unit.</summary>
        public int Amount { get; }

        public static EventEffect Gold(int amount)
        {
            return new EventEffect(EventEffectKind.Gold, amount);
        }

        public static EventEffect Lives(int amount)
        {
            return new EventEffect(EventEffectKind.Lives, amount);
        }

        public static EventEffect Xp(int amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "An event only gives XP.");
            }

            return new EventEffect(EventEffectKind.Xp, amount);
        }

        public static EventEffect RandomUnit(int starLevel)
        {
            if (starLevel < 1 || starLevel > SimulationRules.MAX_STAR_LEVEL)
            {
                throw new ArgumentOutOfRangeException(nameof(starLevel));
            }

            return new EventEffect(EventEffectKind.RandomUnit, starLevel);
        }
    }
}
