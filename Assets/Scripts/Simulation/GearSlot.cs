using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>One ability gear piece a unit fights with, and when it may fire again. Two copies of a piece are two slots.</summary>
    internal sealed class GearSlot
    {
        private static readonly GearSlot[] NONE = new GearSlot[0];

        private int readyTick;

        private GearSlot(int index, GearAbility ability)
        {
            Index = index;
            Ability = ability;
        }

        /// <summary>The piece's index in the unit's gear (stat pieces counted too).</summary>
        public int Index { get; }

        public GearAbility Ability { get; }

        /// <summary>True once the piece has fired this fight; a below-half-HP piece fires only once.</summary>
        public bool HasFired { get; private set; }

        public bool IsReady(int tick)
        {
            return tick >= readyTick;
        }

        /// <summary>Marks the piece fired at <paramref name="tick"/>: it waits <see cref="SimulationRules.GEAR_COOLDOWN_TICKS"/> before it can fire again.</summary>
        public void Fire(int tick)
        {
            HasFired = true;
            readyTick = tick + SimulationRules.GEAR_COOLDOWN_TICKS;
        }

        /// <summary>A slot for each ability piece in <paramref name="gear"/>, in gear order.</summary>
        public static IReadOnlyList<GearSlot> ListFor(IReadOnlyList<GearPiece> gear)
        {
            List<GearSlot> slots = null;
            for (int i = 0; i < gear.Count; i++)
            {
                if (gear[i].Ability != null)
                {
                    slots ??= new List<GearSlot>();
                    slots.Add(new GearSlot(i, gear[i].Ability));
                }
            }

            return (IReadOnlyList<GearSlot>)slots ?? NONE;
        }
    }
}
