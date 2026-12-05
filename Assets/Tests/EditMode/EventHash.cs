using System.Collections.Generic;

namespace Autobattler.Simulation.Tests
{
    /// <summary>An FNV-1a hash over every field of every event, to compare whole fights.</summary>
    internal static class EventHash
    {
        private const uint OFFSET_BASIS = 2166136261u;
        private const uint PRIME = 16777619u;

        public static uint Compute(IReadOnlyList<BattleEvent> events)
        {
            uint hash = OFFSET_BASIS;
            foreach (BattleEvent e in events)
            {
                hash = Mix(hash, e.Tick);
                hash = Mix(hash, (int)e.Type);
                hash = Mix(hash, e.UnitId);
                hash = Mix(hash, e.OtherUnitId);
                hash = Mix(hash, e.Amount);
                hash = Mix(hash, e.IsCrit ? 1 : 0);
                hash = Mix(hash, e.IsBackstab ? 1 : 0);
                hash = Mix(hash, e.IsThorns ? 1 : 0);
                hash = Mix(hash, e.IsExecute ? 1 : 0);
                hash = Mix(hash, e.IsPoison ? 1 : 0);
                hash = Mix(hash, e.IsBurn ? 1 : 0);
                hash = Mix(hash, e.IsHollowSave ? 1 : 0);
                hash = Mix(hash, e.IsThornbush ? 1 : 0);
                hash = Mix(hash, e.Absorbed);
                hash = Mix(hash, (int)e.DamageType);
                hash = Mix(hash, (int)e.Status);
                hash = Mix(hash, e.From.Column);
                hash = Mix(hash, e.From.Row);
                hash = Mix(hash, e.To.Column);
                hash = Mix(hash, e.To.Row);
                hash = Mix(hash, (int)e.Winner);
            }

            return hash;
        }

        private static uint Mix(uint hash, int value)
        {
            unchecked
            {
                uint bits = (uint)value;
                for (int i = 0; i < 4; i++)
                {
                    hash ^= (bits >> (8 * i)) & 0xFFu;
                    hash *= PRIME;
                }

                return hash;
            }
        }
    }
}
