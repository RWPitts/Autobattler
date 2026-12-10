using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>
    /// The 10 class capstones built on existing engine pieces (step 5j.3 C1): each acts in a fight, the picked capstone reaches the
    /// fight from the board, and the level-20 pick offers the capstones with data. Act 1 never reaches level 20, so the fights
    /// here place their units by hand.
    /// </summary>
    public class CapstoneTests
    {
        private const string CATALOG_PATH = "Assets/Data/Practice/Temp_UnitCatalog.asset";
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";
        private const int SEED = 5;
        private const int NEVER_FULL = 100000;
        private const int SOLID = 100000;

        private static UnitDefinition Unit(string name, int hp, int damage, int range = 1, AbilityDefinition ability = null, int maxMana = NEVER_FULL,
            UnitPassive passive = UnitPassive.None, int classId = UnitDefinition.NO_CLASS, int moveInterval = SimulationRules.DEFAULT_MOVE_INTERVAL)
        {
            return new UnitDefinition(name, hp, damage, attackRange: range, critEvery: 0, maxMana: maxMana, ability: ability, passive: passive,
                classId: classId, moveInterval: moveInterval);
        }

        private static UnitPlacement Place(UnitDefinition unit, int column, int row, ClassCapstone capstone = ClassCapstone.None, UnitDefinition capstoneUnit = null)
        {
            return new UnitPlacement(unit, 1, new Cell(column, row), capstone: capstone, capstoneUnit: capstoneUnit);
        }

        private static BattleResult Fight(IEnumerable<UnitPlacement> teamA, IEnumerable<UnitPlacement> teamB)
        {
            return BattleEngine.Simulate(SEED, new TeamSetup(teamA), new TeamSetup(teamB));
        }

        private static IEnumerable<BattleEvent> Of(BattleResult result, BattleEventType type, int unitId)
        {
            return result.Events.Where(e => e.Type == type && e.UnitId == unitId);
        }

        [Test]
        public void LastStandTakesOneKillingBlowAimedAtAnAllyNextToIt()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Paladin", 50, 1), 3, 1, ClassCapstone.LastStand), Place(Unit("Ally", 10, 1), 3, 2) },
                new[] { Place(Unit("Brute", SOLID, 100), 3, 3) });

            BattleEvent guard = Of(result, BattleEventType.Guarded, 0).Single();
            BattleEvent paladinHit = Of(result, BattleEventType.Damaged, 0).First(e => e.Tick == guard.Tick);
            BattleEvent allyDied = Of(result, BattleEventType.Died, 1).Single();

            Assert.AreEqual(1, guard.OtherUnitId, "it takes the blow aimed at the ally");
            Assert.AreEqual(49, paladinHit.Amount, "it survives the 100 damage at 1 HP");
            Assert.That(allyDied.Tick, Is.GreaterThan(guard.Tick), "once a fight: the next killing blow lands");
        }

        [Test]
        public void MartyrdomHealsEveryAllyAndOverhealingBecomesAShield()
        {
            BattleResult result = Fight(
                new[]
                {
                    Place(Unit("Cleric", 600, 1), 3, 2, ClassCapstone.Martyrdom),
                    Place(Unit("Hurt", 1000, 1, range: 6), 3, 0).StartingAtHalfHp(),
                    Place(Unit("Whole", 1000, 1, range: 6), 0, 0),
                },
                new[] { Place(Unit("Brute", SOLID, 1000), 3, 3) });

            int fell = Of(result, BattleEventType.Died, 0).Single().Tick;
            BattleEvent healed = Of(result, BattleEventType.Healed, 1).Single(e => e.OtherUnitId == 0);

            Assert.AreEqual(fell, healed.Tick);
            Assert.AreEqual(500, healed.Amount, "the hurt ally heals to full");
            Assert.AreEqual(100, Of(result, BattleEventType.ShieldApplied, 1).Single(e => e.OtherUnitId == 0).Amount, "600 healing, 500 of it used");
            Assert.AreEqual(600, Of(result, BattleEventType.ShieldApplied, 2).Single(e => e.OtherUnitId == 0).Amount, "a whole ally gets it all as a shield");
        }

        [Test]
        public void HallowedGroundKeepsAlliesNextToItFromBeingStunnedRootedFrozenOrCharmed()
        {
            var state = new BattleState(SEED,
                new TeamSetup(new[] { Place(Unit("Cleric", 100, 1), 3, 0, ClassCapstone.HallowedGround), Place(Unit("Near", 100, 1), 3, 1), Place(Unit("Far", 100, 1), 0, 2) }),
                new TeamSetup(new[] { Place(Unit("Enemy", 100, 1), 3, 4) }));

            foreach (StatusKind kind in new[] { StatusKind.Stun, StatusKind.Root, StatusKind.Freeze, StatusKind.Charm })
            {
                Assert.IsTrue(Immunities.BlocksStatus(state, state.Units[1], kind), "an ally next to it ignores " + kind);
                Assert.IsFalse(Immunities.BlocksStatus(state, state.Units[2], kind), "an ally away from it doesn't");
                Assert.IsFalse(Immunities.BlocksStatus(state, state.Units[0], kind), "the Cleric itself doesn't");
            }

            Assert.IsFalse(Immunities.BlocksStatus(state, state.Units[1], StatusKind.Hex), "other statuses still land");
        }

        [Test]
        public void WildGrowthGrowsATreantEvery8SecondsWithAtMost2Alive()
        {
            UnitDefinition treant = Unit("Treant", SOLID, 1);
            BattleResult result = Fight(
                new[] { Place(Unit("Druid", SOLID, 1, range: 6), 3, 0, ClassCapstone.WildGrowth, treant) },
                new[] { Place(Unit("Wall", SOLID, 1), 3, 5) });

            List<BattleEvent> grown = result.Events
                .Where(e => e.Type == BattleEventType.Summoned && e.OtherUnitId == 0 && e.Tick < SimulationRules.SUDDEN_DEATH_START_TICKS).ToList();

            Assert.AreEqual(2, grown.Count, "both treants stand until sudden death, so no third grows");
            Assert.AreEqual(SimulationRules.WILD_GROWTH_TICKS, grown[0].Tick);
            Assert.AreEqual(SimulationRules.WILD_GROWTH_TICKS * 2, grown[1].Tick);
            Assert.That(BattleGrid.Distance(new Cell(3, 0), grown[0].To), Is.EqualTo(1), "next to the Druid");
        }

        [Test]
        public void WildGrowthOnADruidWhoseMoveGrowsATreantGrowsThatOne()
        {
            UnitDefinition ownTreant = Unit("Own treant", 777, 1);
            var grow = new AbilityDefinition("Grow", AbilityTargeting.Self, AbilityEffect.Summon(ownTreant));
            BattleResult result = Fight(
                new[] { Place(Unit("Grove Keeper", SOLID, 1, ability: grow), 3, 0, ClassCapstone.WildGrowth, Unit("Plain treant", 999, 1)) },
                new[] { Place(Unit("Wall", SOLID, 1), 3, 5) });

            BattleEvent grown = result.Events.First(e => e.Type == BattleEventType.Summoned && e.OtherUnitId == 0);

            Assert.AreEqual(777, grown.Amount);
        }

        [Test]
        public void TwinCastFiresTheMoveASecondTimeAtHalfPower()
        {
            var bolt = new AbilityDefinition("Bolt", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 100));
            BattleResult result = Fight(
                new[] { Place(Unit("Wizard", SOLID, 1, range: 6, ability: bolt, maxMana: SimulationRules.MANA_PER_ATTACK), 3, 0, ClassCapstone.TwinCast) },
                new[] { Place(Unit("Wall", SOLID, 1, range: 6), 3, 5) });

            int[] boltHits = Of(result, BattleEventType.Damaged, 1).Where(e => e.OtherUnitId == 0 && e.DamageType == DamageType.Magic).Select(e => e.Amount).Take(4).ToArray();

            CollectionAssert.AreEqual(new[] { 100, 50, 100, 50 }, boltHits, "each cast fires again at half, never a third time");
        }

        [Test]
        public void TwinCastOnARimeBurstFreezesASecondTimeAtHalfTheDuration()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Frostcaller", SOLID, 1, passive: UnitPassive.RimBurst), 3, 2, ClassCapstone.TwinCast) },
                new[] { Place(Unit("Brute", SOLID, 1), 3, 3) });

            List<BattleEvent> freezes = Of(result, BattleEventType.StatusApplied, 1).Where(e => e.Status == StatusKind.Freeze && e.OtherUnitId == 0).ToList();

            Assert.AreEqual(2, freezes.Count, "once a fight, plus its second firing");
            Assert.AreEqual(SimulationRules.RIME_BURST_FREEZE_TICKS, freezes[0].Amount);
            Assert.AreEqual(SimulationRules.RIME_BURST_FREEZE_TICKS / 2, freezes[1].Amount);
            Assert.AreEqual(freezes[0].Tick + SimulationRules.RIME_BURST_FREEZE_TICKS, freezes[1].Tick, "the second freeze fires as the first ends");
        }

        [Test]
        public void BlinkTeleportsAwayFromAnEnemyNextToItEvery4SecondsAtMost()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Wizard", SOLID, 1, range: 6), 3, 2, ClassCapstone.Blink) },
                new[] { Place(Unit("Diver", SOLID, 1), 3, 3) });

            List<BattleEvent> blinks = Of(result, BattleEventType.Moved, 0).ToList();

            Assert.That(blinks.Count, Is.GreaterThanOrEqualTo(2), "the diver keeps catching up");
            Assert.AreEqual(0, blinks[0].Tick, "the enemy starts next to it");
            Assert.That(BattleGrid.Distance(blinks[0].To, new Cell(3, 3)), Is.GreaterThan(1), "it lands away from the enemy");
            for (int i = 1; i < blinks.Count; i++)
            {
                Assert.That(blinks[i].Tick - blinks[i - 1].Tick, Is.GreaterThanOrEqualTo(SimulationRules.BLINK_WAIT_TICKS));
            }
        }

        [TestCase(ClassCapstone.EagleEye, false)]
        [TestCase(ClassCapstone.None, true)]
        public void EagleEyeOnAPassiveRangerShootsAcrossTheWholeBoard(ClassCapstone capstone, bool walks)
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Sharpshooter", SOLID, 1, range: 3, passive: UnitPassive.Deadeye), 0, 0, capstone) },
                new[] { Place(Unit("Far shooter", SOLID, 1, range: 6), 6, 5) });

            int firstShot = Of(result, BattleEventType.Attacked, 0).First().Tick;

            Assert.AreEqual(walks, Of(result, BattleEventType.Moved, 0).Any(e => e.Tick < firstShot));
        }

        [Test]
        public void ShadowStepLeapsBehindTheLowestHpEnemyAfterAKillAndAttacksAtOnce()
        {
            BattleResult result = Fight(
                new[]
                {
                    Place(Unit("Rogue", SOLID, 1000, classId: ClassIds.ROGUE), 3, 2, ClassCapstone.ShadowStep),
                    Place(Unit("Rogue friend", SOLID, 1, classId: ClassIds.ROGUE), 0, 0),
                },
                new[] { Place(Unit("Weak", 10, 1), 3, 3), Place(Unit("Prey", 2000, 1, range: 6), 2, 4), Place(Unit("Tough", 5000, 1, range: 6), 5, 4) });

            int kill = Of(result, BattleEventType.Died, 2).Single().Tick;
            BattleEvent leap = Of(result, BattleEventType.Moved, 0).First(e => e.Tick >= kill);
            BattleEvent attack = Of(result, BattleEventType.Attacked, 0).First(e => e.OtherUnitId == 3);
            BattleEvent hit = Of(result, BattleEventType.Damaged, 3).First(e => e.OtherUnitId == 0);

            Assert.AreEqual(kill, leap.Tick);
            Assert.AreEqual(new Cell(2, 5), leap.To, "behind the prey");
            Assert.AreEqual(kill, attack.Tick, "it attacks at once");
            Assert.IsTrue(hit.IsCrit, "a new target, so the Rogue trait crits");
        }

        [Test]
        public void BloodlustAdds10PercentForEachEnemyFallenNextToIt()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Barbarian", SOLID, 100), 3, 2, ClassCapstone.Bloodlust) },
                new[] { Place(Unit("Weak", 50, 1), 3, 3), Place(Unit("Weak", 50, 1), 2, 3), Place(Unit("Wall", SOLID, 1, range: 6), 3, 5) });

            int bothFell = Of(result, BattleEventType.Died, 1).Concat(Of(result, BattleEventType.Died, 2)).Max(e => e.Tick);
            BattleEvent later = Of(result, BattleEventType.Damaged, 3).First(e => e.OtherUnitId == 0 && e.Tick > bothFell);

            Assert.AreEqual(120, later.Amount);
        }

        [Test]
        public void RampageBasicAttacksHitEveryEnemyNextToIt()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Barbarian", SOLID, 10), 3, 2, ClassCapstone.Rampage) },
                new[] { Place(Unit("Left", SOLID, 1), 2, 3), Place(Unit("Middle", SOLID, 1), 3, 3), Place(Unit("Right", SOLID, 1), 4, 3), Place(Unit("Far", SOLID, 1, range: 6), 3, 5) });

            int firstSwing = Of(result, BattleEventType.Attacked, 0).First().Tick;
            int[] hit = result.Events.Where(e => e.Type == BattleEventType.Damaged && e.OtherUnitId == 0 && e.Tick == firstSwing).Select(e => e.UnitId).OrderBy(id => id).ToArray();

            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, hit);
        }

        [Test]
        public void ThePickedCapstoneReachesTheFightFromTheBoard()
        {
            UnitDefinition treant = Unit("Treant", 100, 1);
            var options = new PromotionOptions(false, false, true, true, new CapstoneRule(ClassCapstone.TwinCast), new CapstoneRule(ClassCapstone.WildGrowth, treant));
            var entry = new CatalogEntry("Druid", 1, UnitClass.Druid, options);
            var entries = new List<CatalogEntry> { entry };
            for (int i = 0; i < RunRules.CLASS_COUNT; i++)
            {
                if ((UnitClass)i != UnitClass.Druid)
                {
                    entries.Add(new CatalogEntry(((UnitClass)i).ToString(), 1, (UnitClass)i));
                }
            }

            var prep = new PrepState(new UnitCatalog(entries), 1, 0);
            int level = RunRules.PickLevel(PromotionPick.Capstone);
            prep.AcquireUnit(entry, level, 0);
            prep.AcquireUnit(entry, level, 0);
            Assert.AreEqual(PrepResult.Ok, prep.PromoteUnit(Slot.Bench(0), PickOption.First));
            Assert.AreEqual(PrepResult.Ok, prep.PromoteUnit(Slot.Bench(0), PickOption.First));
            Assert.AreEqual(PrepResult.Ok, prep.PromoteUnit(Slot.Bench(0), PickOption.Second));
            prep.MoveUnit(Slot.Bench(0), Slot.Board(new Cell(0, 0)));
            prep.MoveUnit(Slot.Bench(1), Slot.Board(new Cell(1, 0)));

            TeamSetup team = prep.BuildTeam((id, form) => Unit(id, 100, 1));

            Assert.AreEqual(ClassCapstone.WildGrowth, team.Placements[0].Capstone, "the picked capstone");
            Assert.AreSame(treant, team.Placements[0].CapstoneUnit);
            Assert.AreEqual(ClassCapstone.None, team.Placements[1].Capstone, "a copy that hasn't picked");
        }

        [TestCase(UnitClass.Paladin, ClassCapstone.LastStand, ClassCapstone.None)]
        [TestCase(UnitClass.Rogue, ClassCapstone.ShadowStep, ClassCapstone.None)]
        [TestCase(UnitClass.Druid, ClassCapstone.WildGrowth, ClassCapstone.None)]
        [TestCase(UnitClass.Wizard, ClassCapstone.TwinCast, ClassCapstone.Blink)]
        [TestCase(UnitClass.Cleric, ClassCapstone.HallowedGround, ClassCapstone.Martyrdom)]
        [TestCase(UnitClass.Ranger, ClassCapstone.EagleEye, ClassCapstone.None)]
        [TestCase(UnitClass.Warlock, ClassCapstone.None, ClassCapstone.None)]
        [TestCase(UnitClass.Barbarian, ClassCapstone.Bloodlust, ClassCapstone.Rampage)]
        public void TheLevel20PickOffersTheClasssBuiltCapstones(UnitClass unitClass, ClassCapstone first, ClassCapstone second)
        {
            GameTextTable table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));
            var catalog = AssetDatabase.LoadAssetAtPath<UnitCatalogAsset>(CATALOG_PATH);
            List<CatalogEntry> entries = catalog.BuildCatalog().Entries.Where(e => e.Class == unitClass).ToList();
            Assert.That(entries, Is.Not.Empty);

            int expectedCards = (first != ClassCapstone.None ? 1 : 0) + (second != ClassCapstone.None ? 1 : 0);
            foreach (CatalogEntry entry in entries)
            {
                int cards = new[] { PickOption.First, PickOption.Second }.Count(option => entry.Options.Has(PromotionPick.Capstone, PickOption.First, option));
                Assert.AreEqual(expectedCards, cards, entry.Id);
                Assert.AreEqual(first, entry.Options.CapstoneOf(PickOption.First).Kind, entry.Id);
                Assert.AreEqual(second, entry.Options.CapstoneOf(PickOption.Second).Kind, entry.Id);
            }

            foreach (PickOption option in new[] { PickOption.First, PickOption.Second })
            {
                CapstoneCatalogAsset.Capstone capstone = catalog.Capstones.Get(unitClass, option);
                if (capstone != null)
                {
                    Assert.That(table.Get(capstone.NameKey, GameTextTable.FALLBACK_LANGUAGE), Does.Not.StartWith("#"), capstone.NameKey);
                    Assert.That(table.Get(capstone.LineKey, GameTextTable.FALLBACK_LANGUAGE), Does.Not.StartWith("#"), capstone.LineKey);
                }
            }

            Assert.AreEqual(first == ClassCapstone.WildGrowth, entries[0].Options.CapstoneOf(PickOption.First).GrownUnit != null, "only Wild Growth grows a unit");
        }
    }
}
