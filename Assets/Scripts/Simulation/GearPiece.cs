using System;
using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>One piece of gear a unit fights with: its name text key, its kind and the stats it raises.</summary>
    public sealed class GearPiece
    {
        public GearPiece(string id, GearKind kind, params GearBuff[] buffs)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("A gear piece needs an id.", nameof(id));
            }

            Id = id;
            Kind = kind;
            Buffs = buffs ?? throw new ArgumentNullException(nameof(buffs));
        }

        /// <summary>The text key of the piece's name.</summary>
        public string Id { get; }

        public GearKind Kind { get; }
        public IReadOnlyList<GearBuff> Buffs { get; }
    }
}
