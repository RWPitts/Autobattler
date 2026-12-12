using System.Collections.Generic;
using System.Linq;
using Autobattler.Simulation;

namespace Autobattler.Tests
{
    /// <summary>Hand-placed fights for the capstone tests: plain units, placements with a capstone, and event lookups.</summary>
    internal static class CapstoneFights
    {
        public const int SEED = 5;
        public const int NEVER_FULL = 100000;
        public const int SOLID = 100000;

        public static UnitDefinition Unit(string name, int hp, int damage, int range = 1, AbilityDefinition ability = null, int maxMana = NEVER_FULL,
            UnitPassive passive = UnitPassive.None, int classId = UnitDefinition.NO_CLASS, int moveInterval = SimulationRules.DEFAULT_MOVE_INTERVAL)
        {
            return new UnitDefinition(name, hp, damage, attackRange: range, critEvery: 0, maxMana: maxMana, ability: ability, passive: passive,
                classId: classId, moveInterval: moveInterval);
        }

        /// <param name="second">A Legend's other capstone.</param>
        public static UnitPlacement Place(UnitDefinition unit, int column, int row, ClassCapstone capstone = ClassCapstone.None, UnitDefinition capstoneUnit = null,
            ClassCapstone second = ClassCapstone.None)
        {
            return new UnitPlacement(unit, 1, new Cell(column, row), capstone: capstone, capstoneUnit: capstoneUnit, secondCapstone: second);
        }

        public static BattleResult Fight(IEnumerable<UnitPlacement> teamA, IEnumerable<UnitPlacement> teamB)
        {
            return BattleEngine.Simulate(SEED, new TeamSetup(teamA), new TeamSetup(teamB));
        }

        public static IEnumerable<BattleEvent> Of(BattleResult result, BattleEventType type, int unitId)
        {
            return result.Events.Where(e => e.Type == type && e.UnitId == unitId);
        }

        public static BattleState State(UnitPlacement[] teamA, UnitPlacement[] teamB)
        {
            return new BattleState(SEED, new TeamSetup(teamA), new TeamSetup(teamB));
        }

        public static IEnumerable<BattleEvent> Of(BattleState state, BattleEventType type)
        {
            return state.Events.Where(e => e.Type == type);
        }
    }
}
