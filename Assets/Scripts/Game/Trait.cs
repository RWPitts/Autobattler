using System;
using Autobattler.Run;
using Autobattler.Simulation;

namespace Autobattler
{
    /// <summary>One trait the traits panel can show: a class (Paladin, Rogue and so on) or an origin (Radiant, Frostborn and so on), with its two breakpoints.</summary>
    public readonly struct Trait : IEquatable<Trait>
    {
        private Trait(bool isClass, UnitClass unitClass, UnitOrigin origin)
        {
            IsClass = isClass;
            Class = unitClass;
            Origin = origin;
        }

        public bool IsClass { get; }

        /// <summary>The class, when <see cref="IsClass"/>.</summary>
        public UnitClass Class { get; }

        /// <summary>The origin, when not <see cref="IsClass"/>.</summary>
        public UnitOrigin Origin { get; }

        /// <summary>The first breakpoint: this many different units of the trait on the board.</summary>
        public int Small => IsClass ? TraitRules.CLASS_SMALL : TraitRules.ORIGIN_SMALL;

        /// <summary>The second breakpoint. Its effect adds to the first one's.</summary>
        public int Full => IsClass ? TraitRules.CLASS_FULL : TraitRules.ORIGIN_FULL;

        /// <summary>The breakpoint at <paramref name="index"/>: 0 is <see cref="Small"/>, 1 is <see cref="Full"/>.</summary>
        public int Breakpoint(int index)
        {
            return index == 0 ? Small : Full;
        }

        /// <summary>The number of breakpoints every trait has.</summary>
        public const int BREAKPOINT_COUNT = 2;

        public static Trait Of(UnitClass unitClass)
        {
            return new Trait(true, unitClass, UnitOrigin.None);
        }

        public static Trait Of(UnitOrigin origin)
        {
            return new Trait(false, default, origin);
        }

        /// <summary>Whether a unit has this trait.</summary>
        public bool IsOn(UnitDefinition unit)
        {
            return IsClass ? unit.ClassId == (int)Class : Origin != UnitOrigin.None && unit.Origin == Origin;
        }

        public bool Equals(Trait other)
        {
            return IsClass == other.IsClass && (IsClass ? Class == other.Class : Origin == other.Origin);
        }

        public override bool Equals(object obj)
        {
            return obj is Trait other && Equals(other);
        }

        public override int GetHashCode()
        {
            return IsClass ? (int)Class : 100 + (int)Origin;
        }

        public override string ToString()
        {
            return IsClass ? Class.ToString() : Origin.ToString();
        }
    }
}
