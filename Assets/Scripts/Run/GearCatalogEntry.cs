using System;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>One piece of gear a run can hand out or make: its id, its kind, its price and the piece a unit fights with.</summary>
    public sealed class GearCatalogEntry
    {
        public GearCatalogEntry(GearPiece piece)
        {
            Piece = piece ?? throw new ArgumentNullException(nameof(piece));
            Price = RunRules.GearPrice(piece.Kind);
            Owned = new OwnedGear(piece.Id, piece.Kind == GearKind.Masterwork);
        }

        private GearCatalogEntry(GearPiece piece, int price, OwnedGear owned)
        {
            Piece = piece;
            Price = price;
            Owned = owned;
        }

        /// <summary>The text key of the piece's name.</summary>
        public string Id => Piece.Id;

        public GearKind Kind => Piece.Kind;

        /// <summary>What the piece costs (<see cref="RunRules.GearPrice"/>); for a combined piece, what it is worth (<see cref="RunRules.CombinedGearPrice"/>).</summary>
        public int Price { get; }

        /// <summary>What selling the piece from the Armory gives back (<see cref="RunRules.GearSellPrice"/>).</summary>
        public int SellPrice => RunRules.GearSellPrice(Price);

        /// <summary>The fight's version of the piece.</summary>
        public GearPiece Piece { get; }

        /// <summary>The piece as the player owns it.</summary>
        public OwnedGear Owned { get; }

        /// <summary>The piece the blacksmith makes from two normal pieces: both buffs (in the sorted order of their ids), named by <paramref name="nameKey"/>.</summary>
        internal static GearCatalogEntry Combine(GearCatalogEntry first, GearCatalogEntry second, string nameKey)
        {
            if (string.CompareOrdinal(first.Id, second.Id) > 0)
            {
                (first, second) = (second, first);
            }

            var buffs = new GearBuff[first.Piece.Buffs.Count + second.Piece.Buffs.Count];
            for (int i = 0; i < first.Piece.Buffs.Count; i++)
            {
                buffs[i] = first.Piece.Buffs[i];
            }

            for (int i = 0; i < second.Piece.Buffs.Count; i++)
            {
                buffs[first.Piece.Buffs.Count + i] = second.Piece.Buffs[i];
            }

            var piece = new GearPiece(nameKey, GearKind.Combined, buffs);
            int price = RunRules.CombinedGearPrice(first.Price, second.Price);
            return new GearCatalogEntry(piece, price, OwnedGear.Combined(first.Id, second.Id));
        }
    }
}
