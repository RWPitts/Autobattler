using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>The pieces of gear the player owns that no unit wears. It holds any number of them.</summary>
    public sealed class Armory
    {
        private readonly List<OwnedGear> pieces = new List<OwnedGear>();

        public IReadOnlyList<OwnedGear> Pieces => pieces;

        public bool Has(int index)
        {
            return index >= 0 && index < pieces.Count;
        }

        internal void Add(OwnedGear piece)
        {
            pieces.Add(piece);
        }

        internal void AddAll(IEnumerable<OwnedGear> added)
        {
            pieces.AddRange(added);
        }

        /// <summary>Puts another piece in the place of the piece at an index.</summary>
        internal void ReplaceAt(int index, OwnedGear piece)
        {
            pieces[index] = piece;
        }

        /// <summary>Takes the piece at an index out of the Armory and returns it.</summary>
        internal OwnedGear TakeAt(int index)
        {
            OwnedGear piece = pieces[index];
            pieces.RemoveAt(index);
            return piece;
        }
    }
}
