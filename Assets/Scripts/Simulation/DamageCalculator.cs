using System;

namespace Autobattler.Simulation
{
    /// <summary>
    /// Turns a base damage into the damage a defender takes: crit, then counter multiplier, then armor or magic
    /// resist. The whole chain is one integer division, so it rounds down once and never drops below 1.
    /// </summary>
    public static class DamageCalculator
    {
        public static int Calculate(int baseDamage, DamageType type, bool isCrit, int counterPermille, int armor, int magicResist)
        {
            long resistance = type == DamageType.Physical ? armor : magicResist;
            long critPermille = isCrit ? SimulationRules.CRIT_MULTIPLIER_PERMILLE : SimulationRules.PERMILLE;

            long numerator = baseDamage * critPermille * counterPermille * SimulationRules.ARMOR_SCALE;
            long denominator = (long)SimulationRules.PERMILLE * SimulationRules.PERMILLE
                               * (SimulationRules.ARMOR_SCALE + Math.Max(0, resistance));

            return (int)Math.Max(1, numerator / denominator);
        }
    }
}
