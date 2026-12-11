using System;

namespace Autobattler.Run
{
    /// <summary>One face of a Recruit die: its kind and, for a Class or Gilded face, its class (the class is unused by the other kinds).</summary>
    public readonly struct DieFace : IEquatable<DieFace>
    {
        private DieFace(FaceKind kind, UnitClass unitClass)
        {
            Kind = kind;
            Class = unitClass;
        }

        public FaceKind Kind { get; }

        /// <summary>The class of a Class or Gilded face; meaningless for the other kinds.</summary>
        public UnitClass Class { get; }

        /// <summary>Whether the face names a class itself (Class or Gilded).</summary>
        public bool HasClass => HasOwnClass(Kind);

        /// <summary>Whether the face counts toward a die's limit of Gold and Gear faces.</summary>
        public bool IsGoldOrGear => Kind == FaceKind.Gold || Kind == FaceKind.Gear;

        /// <summary>Whether the face is a Training or Big Training face, claimed by dragging its die onto a unit.</summary>
        public bool IsTraining => Kind == FaceKind.Training || Kind == FaceKind.BigTraining;

        /// <summary>Whether the face shows a unit when it lands (every kind but Gold, Gear, Training and Big Training).</summary>
        public bool ShowsUnit => !IsGoldOrGear && !IsTraining;

        public static DieFace Of(UnitClass unitClass)
        {
            return new DieFace(FaceKind.Class, unitClass);
        }

        /// <summary>A face of a kind; <paramref name="unitClass"/> is kept only for Class and Gilded faces.</summary>
        public static DieFace Of(FaceKind kind, UnitClass unitClass = default)
        {
            return new DieFace(kind, HasOwnClass(kind) ? unitClass : default);
        }

        public bool Equals(DieFace other)
        {
            return Kind == other.Kind && Class == other.Class;
        }

        public override bool Equals(object obj)
        {
            return obj is DieFace other && Equals(other);
        }

        public override int GetHashCode()
        {
            return ((int)Kind * 31) + (int)Class;
        }

        public override string ToString()
        {
            return HasClass ? Kind + " " + Class : Kind.ToString();
        }

        private static bool HasOwnClass(FaceKind kind)
        {
            return kind == FaceKind.Class || kind == FaceKind.Gilded;
        }
    }
}
