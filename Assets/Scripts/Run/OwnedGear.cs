using System;

namespace Autobattler.Run
{
    /// <summary>
    /// A piece of gear the player owns: which piece (its id, the name text key) and whether it is the Masterwork version.
    /// A piece the blacksmith combined from two normal pieces has both ids (<see cref="Id"/> and <see cref="SecondId"/>,
    /// in sorted order, so A with B is the same piece as B with A).
    /// </summary>
    public readonly struct OwnedGear : IEquatable<OwnedGear>
    {
        public OwnedGear(string id, bool masterwork = false)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("A gear piece needs an id.", nameof(id));
            }

            Id = id;
            Masterwork = masterwork;
            SecondId = null;
        }

        private OwnedGear(string id, string secondId)
        {
            Id = id;
            Masterwork = false;
            SecondId = secondId;
        }

        /// <summary>The id of a piece's single piece, or of the first (in sorted order) of a combined piece's two.</summary>
        public string Id { get; }

        public bool Masterwork { get; }

        /// <summary>The id of the second normal piece of a combined piece; null for any other piece.</summary>
        public string SecondId { get; }

        public bool IsCombined => SecondId != null;

        /// <summary>The piece combined from the normal pieces with these ids (two of the same piece too), in either order.</summary>
        public static OwnedGear Combined(string firstId, string secondId)
        {
            if (string.IsNullOrEmpty(firstId) || string.IsNullOrEmpty(secondId))
            {
                throw new ArgumentException("A combined piece needs two ids.");
            }

            return string.CompareOrdinal(firstId, secondId) <= 0 ? new OwnedGear(firstId, secondId) : new OwnedGear(secondId, firstId);
        }

        public bool Equals(OwnedGear other)
        {
            return Id == other.Id && Masterwork == other.Masterwork && SecondId == other.SecondId;
        }

        public override bool Equals(object obj)
        {
            return obj is OwnedGear other && Equals(other);
        }

        public override int GetHashCode()
        {
            int hash = (Id?.GetHashCode() ?? 0) * 2 + (Masterwork ? 1 : 0);
            return hash * 31 + (SecondId?.GetHashCode() ?? 0);
        }

        public override string ToString()
        {
            if (IsCombined)
            {
                return Id + " + " + SecondId;
            }

            return Masterwork ? Id + " (Masterwork)" : Id;
        }
    }
}
