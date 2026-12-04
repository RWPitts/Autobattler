using System;

namespace Autobattler.Run
{
    /// <summary>A piece of gear the player owns: which piece (its id, the name text key) and whether it is the Masterwork version.</summary>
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
        }

        public string Id { get; }
        public bool Masterwork { get; }

        public bool Equals(OwnedGear other)
        {
            return Id == other.Id && Masterwork == other.Masterwork;
        }

        public override bool Equals(object obj)
        {
            return obj is OwnedGear other && Equals(other);
        }

        public override int GetHashCode()
        {
            return (Id?.GetHashCode() ?? 0) * 2 + (Masterwork ? 1 : 0);
        }

        public override string ToString()
        {
            return Masterwork ? Id + " (Masterwork)" : Id;
        }
    }
}
