using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run.Tests
{
    /// <summary>The content of a test run, built in code: units, enemy groups by stage, elite and boss groups, and four events.</summary>
    internal static class RunTestContent
    {
        /// <summary>The Acts a class's test units join the pool in: 1, 2 and 3.</summary>
        public const int WAVES = 3;

        /// <summary>Every class has a unit for each of the first <see cref="WAVES"/> Acts (ids such as Paladin1, Paladin2, Paladin3: the number is the first Act).</summary>
        public static UnitCatalog WaveUnits()
        {
            var entries = new List<CatalogEntry>();
            for (int i = 0; i < RunRules.CLASS_COUNT; i++)
            {
                var unitClass = (UnitClass)i;
                for (int price = 1; price <= WAVES; price++)
                {
                    entries.Add(new CatalogEntry(unitClass + price.ToString(), price, unitClass));
                }
            }

            return new UnitCatalog(entries);
        }

        /// <summary>A run's content with the given events (the four default ones when none are given).</summary>
        public static RunContent Create(params EventDefinition[] events)
        {
            return new RunContent(WaveUnits(), Groups(), new EventCatalog(events.Length > 0 ? events : DefaultEvents()), Gear());
        }

        public const string BLADE = "gear.test.blade";
        public const string CHARM = "gear.test.charm";
        public const string MAIL = "gear.test.mail";
        public const string TOTEM = "gear.test.totem";

        /// <summary>Two stat pieces (<see cref="BLADE"/>, <see cref="MAIL"/>) in their normal and Masterwork versions and two ability pieces (<see cref="CHARM"/>, <see cref="TOTEM"/>).</summary>
        public static GearCatalog Gear()
        {
            return new GearCatalog(new[]
            {
                new GearPiece(BLADE, GearKind.Normal, new GearBuff(GearStat.AttackDamage, 10)),
                new GearPiece(BLADE, GearKind.Masterwork, new GearBuff(GearStat.AttackDamage, 20)),
                new GearPiece(MAIL, GearKind.Normal, new GearBuff(GearStat.MaxHp, 10)),
                new GearPiece(MAIL, GearKind.Masterwork, new GearBuff(GearStat.MaxHp, 20)),
                new GearPiece(CHARM, new GearAbility(GearTrigger.MoveFires, GearEffect.ShieldSelf, 50)),
                new GearPiece(TOTEM, new GearAbility(GearTrigger.MoveFires, GearEffect.ShieldSelf, 30)),
            });
        }

        /// <summary>Three normal groups for each stage, two elite groups for each of the early and late pools, and one boss group.</summary>
        public static EnemyGroupCatalog Groups()
        {
            var groups = new List<EnemyGroup>();
            foreach (GroupStage stage in new[] { GroupStage.Early, GroupStage.Mid, GroupStage.Late })
            {
                for (int i = 1; i <= 3; i++)
                {
                    groups.Add(Group(stage.ToString().ToLowerInvariant() + "-" + i, GroupKind.Normal, stage, i));
                }
            }

            foreach (GroupStage pool in new[] { GroupStage.Early, GroupStage.Late })
            {
                for (int i = 1; i <= 2; i++)
                {
                    groups.Add(Group("elite-" + pool.ToString().ToLowerInvariant() + "-" + i, GroupKind.Elite, pool, i + 1));
                }
            }

            groups.Add(Group("boss-1", GroupKind.Boss, GroupStage.Late, 3));
            return new EnemyGroupCatalog(groups);
        }

        public static EventDefinition[] DefaultEvents()
        {
            return new[]
            {
                Event("wanderer", Choice("take-gold", EventEffect.Gold(4)), Choice("bargain", EventEffect.Hearts(-1), EventEffect.RandomUnit(3))),
                Event("altar", Choice("pay", EventEffect.Gold(-3), EventEffect.Hearts(1)), Choice("walk-away")),
                Event("spring", Choice("drink", EventEffect.Hearts(1)), Choice("bottle", EventEffect.Gold(-2), EventEffect.Hearts(1))),
                Event("ghost", Choice("accept", EventEffect.RandomUnit(1)), Choice("decline", EventEffect.Gold(2))),
            };
        }

        public static EventDefinition Event(string id, params EventChoice[] choices)
        {
            return new EventDefinition(id, id + ".title", id + ".text", choices);
        }

        public static EventChoice Choice(string textKey, params EventEffect[] effects)
        {
            return new EventChoice(textKey, effects);
        }

        private static EnemyGroup Group(string id, GroupKind kind, GroupStage stage, int size)
        {
            string[] unitIds = { "Paladin1", "Ranger2", "Wizard3" };
            var placements = new List<EnemyPlacement>();
            for (int i = 0; i < size; i++)
            {
                placements.Add(new EnemyPlacement(unitIds[i], 1 + i % 3, 0, 1, new Cell(2 + i, SimulationRules.ROWS - 1)));
            }

            return new EnemyGroup(id, kind, stage, EnemyThreat.DivesBackLine, placements);
        }
    }
}
