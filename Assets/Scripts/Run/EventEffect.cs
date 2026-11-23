using System;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>One thing an event choice does. Build one with <see cref="Gold"/>, <see cref="Hearts"/>, <see cref="Xp"/> or <see cref="RandomUnit"/>.</summary>
    public readonly struct EventEffect
    {
        private EventEffect(EventEffectKind kind, int amount)
        {
            Kind = kind;
            Amount = amount;
        }

        public EventEffectKind Kind { get; }

        /// <summary>Gold or hearts (signed), XP, or the rank of the unit.</summary>
        public int Amount { get; }

        public static EventEffect Gold(int amount)
        {
            return new EventEffect(EventEffectKind.Gold, amount);
        }

        public static EventEffect Hearts(int amount)
        {
            return new EventEffect(EventEffectKind.Hearts, amount);
        }

        public static EventEffect Xp(int amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "An event only gives XP.");
            }

            return new EventEffect(EventEffectKind.Xp, amount);
        }

        public static EventEffect RandomUnit(int rank)
        {
            if (rank < 1 || rank > SimulationRules.MAX_RANK)
            {
                throw new ArgumentOutOfRangeException(nameof(rank));
            }

            return new EventEffect(EventEffectKind.RandomUnit, rank);
        }
    }
}
