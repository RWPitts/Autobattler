using System.Collections.Generic;
using System.Linq;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Small units for the trait tests: shooters that never crit, each with an origin or class and a name of its own.</summary>
    internal static class TraitUnits
    {
        /// <summary>Attacks so rarely (its first attack at tick 500) that it only stands there to make up a trait count.</summary>
        public const int IDLE_INTERVAL = 1000;

        public static UnitDefinition Unit(string name, UnitOrigin origin, int damage = 1, int maxHp = TestUnits.BIG_HP,
            int attackInterval = SimulationRules.DEFAULT_ATTACK_INTERVAL, int attackRange = 6)
        {
            return new UnitDefinition(name, maxHp, damage, attackRange: attackRange, attackInterval: attackInterval, critEvery: 0, origin: origin);
        }

        /// <summary>
        /// Team A units of the origin that only make up the count: idle shooters with names of their own, in column 0 (rows 0 to 2),
        /// far from the units a test watches.
        /// </summary>
        public static IEnumerable<UnitPlacement> Fillers(UnitOrigin origin, int count)
        {
            return Enumerable.Range(0, count).Select(i => Place(Unit("Filler" + i, origin, attackInterval: IDLE_INTERVAL), 0, i));
        }

        /// <summary>Team A: the given placements first (so they keep ids 0, 1, ...), then the fillers.</summary>
        public static TeamSetup TeamA(UnitOrigin origin, int fillers, params UnitPlacement[] placements)
        {
            return new TeamSetup(placements.Concat(Fillers(origin, fillers)));
        }

        /// <summary>A shooter of the class (see <see cref="ClassIds"/>) that never crits, with no origin.</summary>
        public static UnitDefinition ClassUnit(string name, int classId, int damage = 1, int maxHp = TestUnits.BIG_HP,
            int attackInterval = SimulationRules.DEFAULT_ATTACK_INTERVAL, int attackRange = 6, AbilityDefinition ability = null,
            int maxMana = SimulationRules.DEFAULT_MAX_MANA)
        {
            return new UnitDefinition(name, maxHp, damage, attackRange: attackRange, attackInterval: attackInterval, critEvery: 0, maxMana: maxMana,
                classId: classId, ability: ability);
        }

        /// <summary>A team B unit that only stands there: it never attacks within a test's time, never crits and has no traits.</summary>
        public static UnitDefinition Idle(string name, int maxHp = TestUnits.BIG_HP)
        {
            return Unit(name, UnitOrigin.None, maxHp: maxHp, attackInterval: IDLE_INTERVAL);
        }

        /// <summary>Team A: the given placements first (so they keep ids 0, 1, ...), then idle fillers of the class in column 0 (rows 0 up).</summary>
        public static TeamSetup ClassTeam(int classId, int fillers, params UnitPlacement[] placements)
        {
            var filling = Enumerable.Range(0, fillers).Select(i => Place(ClassUnit("Filler" + i, classId, attackInterval: IDLE_INTERVAL), 0, i));
            return new TeamSetup(placements.Concat(filling));
        }
    }
}
