using System;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The class counter wheel, defined once. Each class beats the next one around the wheel: the class that is
    /// strong against another deals <see cref="STRONG_PERMILLE"/> thousandths of normal damage to it, and takes only
    /// <see cref="WEAK_PERMILLE"/> back. Every other pair of classes deals normal damage.
    /// </summary>
    public static class ClassCounters
    {
        public const int STRONG_PERMILLE = 1200;
        public const int WEAK_PERMILLE = 800;

        private static readonly UnitClass[] WHEEL =
        {
            UnitClass.Paladin,
            UnitClass.Ranger,
            UnitClass.Druid,
            UnitClass.Cleric,
            UnitClass.Warlock,
            UnitClass.Barbarian,
            UnitClass.Rogue,
            UnitClass.Wizard,
        };

        /// <summary>Whether the wheel is on in fights. It is off for the monster-enemy test: every pair deals normal damage.</summary>
        public static bool IsOn => false;

        /// <summary>Whether counters exist for this class: the wheel is on and the class is on it.</summary>
        public static bool HasCounters(UnitClass unitClass)
        {
            return IsOn && Array.IndexOf(WHEEL, unitClass) >= 0;
        }

        /// <summary>The counter table fights use: the wheel while it is on, otherwise none (every pair deals normal damage).</summary>
        public static CounterTable ForFights()
        {
            return IsOn ? BuildTable() : CounterTable.NONE;
        }

        /// <summary>The class this class deals extra damage to (and takes less damage from).</summary>
        public static UnitClass StrongVs(UnitClass unitClass)
        {
            return WHEEL[(IndexOf(unitClass) + 1) % WHEEL.Length];
        }

        /// <summary>The class that deals extra damage to this class (and takes less damage from it).</summary>
        public static UnitClass WeakVs(UnitClass unitClass)
        {
            return WHEEL[(IndexOf(unitClass) + WHEEL.Length - 1) % WHEEL.Length];
        }

        /// <summary>The damage multiplier, in thousandths, an attacker of one class deals to a defender of another.</summary>
        public static int Permille(UnitClass attacker, UnitClass defender)
        {
            if (StrongVs(attacker) == defender)
            {
                return STRONG_PERMILLE;
            }

            return WeakVs(attacker) == defender ? WEAK_PERMILLE : SimulationRules.PERMILLE;
        }

        /// <summary>The wheel as the simulation's counter table, for fights to use.</summary>
        public static CounterTable BuildTable()
        {
            var rules = new CounterRule[WHEEL.Length * 2];
            for (int i = 0; i < WHEEL.Length; i++)
            {
                UnitClass unitClass = WHEEL[i];
                rules[i * 2] = new CounterRule((int)unitClass, (int)StrongVs(unitClass), STRONG_PERMILLE);
                rules[i * 2 + 1] = new CounterRule((int)unitClass, (int)WeakVs(unitClass), WEAK_PERMILLE);
            }

            return new CounterTable(rules);
        }

        private static int IndexOf(UnitClass unitClass)
        {
            int index = Array.IndexOf(WHEEL, unitClass);
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(unitClass), unitClass, "Not a class of the wheel.");
            }

            return index;
        }
    }
}
