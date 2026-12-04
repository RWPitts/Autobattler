using System;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>One piece of gear a run can hand out: its id, its kind, its price and the piece a unit fights with.</summary>
    public sealed class GearCatalogEntry
    {
        public GearCatalogEntry(GearPiece piece)
        {
            Piece = piece ?? throw new ArgumentNullException(nameof(piece));
            Price = RunRules.GearPrice(piece.Kind);
        }

        /// <summary>The text key of the piece's name.</summary>
        public string Id => Piece.Id;

        public GearKind Kind => Piece.Kind;

        /// <summary>What the piece costs (<see cref="RunRules.GearPrice"/>).</summary>
        public int Price { get; }

        /// <summary>What selling the piece from the Armory gives back (<see cref="RunRules.GearSellPrice"/>).</summary>
        public int SellPrice => RunRules.GearSellPrice(Price);

        /// <summary>The fight's version of the piece.</summary>
        public GearPiece Piece { get; }

        /// <summary>The piece as the player owns it.</summary>
        public OwnedGear Owned => new OwnedGear(Id, Kind == GearKind.Masterwork);
    }
}
