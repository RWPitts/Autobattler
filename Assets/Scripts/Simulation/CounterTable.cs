using System;

namespace Autobattler.Simulation
{
    /// <summary>One entry of the counter table: attackers of one class deal this multiplier to defenders of another.</summary>
    public readonly struct CounterRule
    {
        public CounterRule(int attackerClass, int defenderClass, int permille)
        {
            AttackerClass = attackerClass;
            DefenderClass = defenderClass;
            Permille = permille;
        }

        public int AttackerClass { get; }
        public int DefenderClass { get; }
        public int Permille { get; }
    }

    /// <summary>The (attacker class, defender class) damage multipliers, in thousandths. Pairs not listed deal 1000.</summary>
    public sealed class CounterTable
    {
        /// <summary>A table with no counters: every pair deals normal damage.</summary>
        public static readonly CounterTable NONE = new CounterTable();

        private readonly int[,] permilles = new int[SimulationRules.MAX_CLASSES, SimulationRules.MAX_CLASSES];

        public CounterTable(params CounterRule[] rules)
        {
            for (int attacker = 0; attacker < SimulationRules.MAX_CLASSES; attacker++)
            {
                for (int defender = 0; defender < SimulationRules.MAX_CLASSES; defender++)
                {
                    permilles[attacker, defender] = SimulationRules.PERMILLE;
                }
            }

            foreach (CounterRule rule in rules)
            {
                if (rule.AttackerClass < 0 || rule.AttackerClass >= SimulationRules.MAX_CLASSES
                    || rule.DefenderClass < 0 || rule.DefenderClass >= SimulationRules.MAX_CLASSES)
                {
                    throw new ArgumentOutOfRangeException(nameof(rules), "Class ids run from 0 to MAX_CLASSES - 1.");
                }

                permilles[rule.AttackerClass, rule.DefenderClass] = rule.Permille;
            }
        }

        public int GetPermille(int attackerClass, int defenderClass)
        {
            return permilles[attackerClass, defenderClass];
        }
    }
}
