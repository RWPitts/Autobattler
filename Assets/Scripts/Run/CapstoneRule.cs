using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>What one capstone does in the fight: its kind, and the unit it grows when the unit's own move grows none (Wild Growth's treant).</summary>
    public readonly struct CapstoneRule
    {
        public CapstoneRule(ClassCapstone kind, UnitDefinition grownUnit = null)
        {
            Kind = kind;
            GrownUnit = grownUnit;
        }

        public ClassCapstone Kind { get; }

        /// <summary>Null for a capstone that grows nothing.</summary>
        public UnitDefinition GrownUnit { get; }
    }
}
