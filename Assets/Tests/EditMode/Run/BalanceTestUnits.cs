using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run.Tests
{
    /// <summary>Eight small units for the balance tests: one per class, all in the Act 1 pool, with stats that grow with their strength (what a unit's price used to be).</summary>
    internal static class BalanceTestUnits
    {
        public static UnitCatalog Catalog()
        {
            return new UnitCatalog(new[]
            {
                new CatalogEntry("paladin", 1, UnitClass.Paladin),
                new CatalogEntry("rogue", 1, UnitClass.Rogue),
                new CatalogEntry("druid", 1, UnitClass.Druid),
                new CatalogEntry("wizard", 1, UnitClass.Wizard),
                new CatalogEntry("cleric", 1, UnitClass.Cleric),
                new CatalogEntry("ranger", 1, UnitClass.Ranger),
                new CatalogEntry("warlock", 1, UnitClass.Warlock),
                new CatalogEntry("barbarian", 1, UnitClass.Barbarian),
            });
        }

        /// <summary>Melee for Paladin, Rogue and Barbarian, range 3 for the casters and range 4 for the Ranger.</summary>
        public static UnitDefinition Definition(string id)
        {
            CatalogEntry entry = Catalog().Find(id);
            bool isMelee = entry.Class == UnitClass.Paladin || entry.Class == UnitClass.Rogue || entry.Class == UnitClass.Barbarian;
            int range = isMelee ? 1 : entry.Class == UnitClass.Ranger ? 4 : 3;
            int strength = Strength(entry.Class);
            return new UnitDefinition(id, 200 + 150 * strength, 10 + 8 * strength, attackRange: range, classId: (int)entry.Class);
        }

        /// <summary>1 to 3: how strong a class's test unit is (the game's old prices).</summary>
        private static int Strength(UnitClass unitClass)
        {
            switch (unitClass)
            {
                case UnitClass.Paladin:
                case UnitClass.Rogue:
                case UnitClass.Cleric:
                    return 2;
                case UnitClass.Druid:
                case UnitClass.Wizard:
                    return 3;
                default:
                    return 1;
            }
        }

        /// <summary>An enemy group of the given units (id, rank) standing in the enemy half, front row first. Their ranks never rise.</summary>
        public static EnemyGroup Group(string id, GroupKind kind, GroupStage stage, params (string unit, int rank)[] units)
        {
            return RisingGroup(id, kind, stage, 0, 1, units);
        }

        /// <summary>Like <see cref="Group"/>, with every unit's rank rising by <paramref name="riseStep"/> every <paramref name="riseEvery"/> floors of the stage.</summary>
        public static EnemyGroup RisingGroup(string id, GroupKind kind, GroupStage stage, int riseEvery, int riseStep, params (string unit, int rank)[] units)
        {
            var placements = new List<EnemyPlacement>();
            for (int i = 0; i < units.Length; i++)
            {
                placements.Add(new EnemyPlacement(units[i].unit, units[i].rank, riseEvery, riseStep, new Cell(i % SimulationRules.COLUMNS, SimulationRules.ROWS_PER_TEAM + i / SimulationRules.COLUMNS)));
            }

            return new EnemyGroup(id, kind, stage, EnemyThreat.DivesBackLine, placements);
        }
    }
}
