using System;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>One thing an event choice does. Build one with <see cref="Gold"/>, <see cref="Hearts"/>, <see cref="Xp"/>, <see cref="RandomUnit"/>, <see cref="RandomGear"/> or <see cref="Face"/>.</summary>
    public readonly struct EventEffect
    {
        private EventEffect(EventEffectKind kind, int amount)
        {
            Kind = kind;
            Amount = amount;
        }

        public EventEffectKind Kind { get; }

        /// <summary>Gold or hearts (signed), XP, the rank of the unit, 1 for a piece of gear, or the <see cref="FaceKind"/> number of a face.</summary>
        public int Amount { get; }

        /// <summary>The kind of earned face a <see cref="EventEffectKind.Face"/> effect gives.</summary>
        public FaceKind FaceKind => (FaceKind)Amount;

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

        public static EventEffect RandomGear()
        {
            return new EventEffect(EventEffectKind.RandomGear, 1);
        }

        /// <summary>An earned face for the spare faces: Wild, Echo or Big Training (the earned faces that need no class).</summary>
        public static EventEffect Face(FaceKind kind)
        {
            if (kind != FaceKind.Wild && kind != FaceKind.Echo && kind != FaceKind.BigTraining)
            {
                throw new ArgumentOutOfRangeException(nameof(kind), "An event gives a Wild, Echo or Big Training face.");
            }

            return new EventEffect(EventEffectKind.Face, (int)kind);
        }
    }
}
