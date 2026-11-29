using System;
using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>
    /// One piece of gear a unit fights with: its name text key, its kind, and the stats it raises or, for an ability
    /// piece, the trigger and effect it adds.
    /// </summary>
    public sealed class GearPiece
    {
        private static readonly GearBuff[] NO_BUFFS = new GearBuff[0];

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

        /// <summary>An ability piece: no buffs, one trigger and one effect.</summary>
        public GearPiece(string id, GearAbility ability) : this(id, GearKind.Ability, NO_BUFFS)
        {
            Ability = ability ?? throw new ArgumentNullException(nameof(ability));
        }

        /// <summary>The text key of the piece's name.</summary>
        public string Id { get; }

        public GearKind Kind { get; }
        public IReadOnlyList<GearBuff> Buffs { get; }

        /// <summary>The trigger and effect of an ability piece; null for a stat piece.</summary>
        public GearAbility Ability { get; }
    }
}
