using System.Collections.Generic;
using System.Linq;
using Autobattler.Simulation;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>What a unit's levels give without a pick (gear slots, Legend) and the ladder of all 8 milestones.</summary>
    public class LadderTests
    {
        private static readonly PromotionOptions EVERYTHING = new PromotionOptions(false, false, true, true,
            ascensions: (UnitClass[])System.Enum.GetValues(typeof(UnitClass)));

        /// <summary>A prep state with one unit per level given, on bench slots 0, 1, ...; every unit has both capstones and every class to ascend to.</summary>
        private static PrepState PrepWith(params int[] levels)
        {
            var entries = new List<CatalogEntry>();
            for (int i = 0; i < RunRules.CLASS_COUNT; i++)
            {
                var unitClass = (UnitClass)i;
                entries.Add(new CatalogEntry(unitClass.ToString(), 1, unitClass, EVERYTHING));
            }

            var catalog = new UnitCatalog(entries);
            var prep = new PrepState(catalog, 1, RICH);
            foreach (int level in levels)
            {
                prep.AcquireUnit(catalog.Find(UnitId(prep, 0)), level, 0);
            }

            return prep;
        }

        /// <summary>Makes every pick open to the unit, taking the first option and the first Ascension on offer.</summary>
        private static void PickEverything(PrepState prep, Slot slot)
        {
            OwnedUnit unit = prep.Roster.Get(slot);
            while (unit.CanPromote)
            {
                PrepResult result = unit.NextPick == PromotionPick.Ascension
                    ? prep.AscendUnit(slot, prep.AscensionChoices(slot)[0])
                    : prep.PromoteUnit(slot, PickOption.First);
                Assert.That(result, Is.EqualTo(PrepResult.Ok));
            }
        }

        [TestCase(1, 1)]
        [TestCase(7, 1)]
        [TestCase(8, 2)]
        [TestCase(16, 2)]
        [TestCase(17, 3)]
        [TestCase(27, 3)]
        public void ARecruitHasTheGearSlotsItsLevelGives(int level, int slots)
        {
            Assert.That(PrepWith(level).Roster.Get(Bench(0)).Slots, Is.EqualTo(slots));
        }

        [Test]
        public void SlotsOpenAsAUnitLevelsAndAForgedSlotIsNotAddedOnTop()
        {
            PrepState prep = PrepWith(7, 7);
            OwnedUnit plain = prep.Roster.Get(Bench(0));
            OwnedUnit forged = prep.Roster.Get(Bench(1));
            forged.AddSlot();

            plain.AddXp(UnitXp.ToNextRank(plain.Rank));
            forged.AddXp(UnitXp.ToNextRank(forged.Rank));

            Assert.That(plain.Slots, Is.EqualTo(2));
            Assert.That(forged.Slots, Is.EqualTo(2), "the Forge opened level 8's slot early");

            forged.AddSlot();
            while (forged.Rank < RunRules.THIRD_SLOT_LEVEL)
            {
                forged.AddXp(UnitXp.ToNextRank(forged.Rank));
            }

            Assert.That(forged.Slots, Is.EqualTo(RunRules.MAX_SLOTS));
        }

        [Test]
        public void LegendTurnsOnTheOtherCapstoneFromLevel26OnceOneIsPicked()
        {
            PrepState prep = PrepWith(RunRules.LEGEND_LEVEL - 1, RunRules.LEGEND_LEVEL);
            OwnedUnit below = prep.Roster.Get(Bench(0));
            OwnedUnit legend = prep.Roster.Get(Bench(1));
            Assert.That(legend.LegendCapstone, Is.EqualTo(PickOption.None), "no capstone picked yet");

            PickEverything(prep, Bench(0));
            PickEverything(prep, Bench(1));

            Assert.That(below.LegendCapstone, Is.EqualTo(PickOption.None));
            Assert.That(legend.LegendCapstone, Is.EqualTo(PickOption.Second));
        }

        [Test]
        public void TheLadderHas8MilestonesInLevelOrder()
        {
            PrepState prep = PrepWith(1);

            IReadOnlyList<LadderNode> ladder = UnitLadder.For(prep.Roster.Get(Bench(0)));

            Assert.That(ladder.Select(node => node.Level), Is.EqualTo(new[] { 5, 8, 11, 14, 17, 20, 23, 26 }));
            Assert.That(ladder.Select(node => node.Kind), Is.EqualTo(new[]
            {
                LadderKind.Branch, LadderKind.SecondSlot, LadderKind.ClassUpgrade, LadderKind.Upgrade,
                LadderKind.ThirdSlot, LadderKind.Capstone, LadderKind.Ascension, LadderKind.Legend,
            }));
            Assert.That(ladder.Select(node => node.State), Is.All.EqualTo(LadderState.Locked));
        }

        [Test]
        public void TheDrillmasterMovesTheFirstThreePicksOnTheLadder()
        {
            PrepState prep = PrepWith(1);
            prep.Bonuses.SetLeader(LeaderKind.Drillmaster);

            IReadOnlyList<LadderNode> ladder = UnitLadder.For(prep.Roster.Get(Bench(0)));

            Assert.That(ladder.Select(node => node.Level), Is.EqualTo(new[] { 3, 8, 11, 12, 17, 18, 23, 26 }));
            Assert.That(ladder.Select(node => node.Kind).Take(4), Is.EqualTo(new[] { LadderKind.Branch, LadderKind.SecondSlot, LadderKind.ClassUpgrade, LadderKind.Upgrade }));
        }

        [Test]
        public void TheLadderShowsWhatIsReachedAndWhichPickIsOpen()
        {
            PrepState prep = PrepWith(RunRules.LEGEND_LEVEL);
            OwnedUnit unit = prep.Roster.Get(Bench(0));

            LadderState[] unpicked = UnitLadder.For(unit).Select(node => node.State).ToArray();
            PickEverything(prep, Bench(0));

            Assert.That(unpicked, Is.EqualTo(new[]
            {
                LadderState.PickOpen, LadderState.Reached, LadderState.Reached, LadderState.Locked,
                LadderState.Reached, LadderState.Locked, LadderState.Locked, LadderState.Locked,
            }), "the later picks and Legend wait for the branch");
            Assert.That(UnitLadder.For(unit).Select(node => node.State), Is.All.EqualTo(LadderState.Reached));
        }

        [Test]
        public void ARecruitsLadderHasItsFirstPickOpenAndTheSlotsOfItsLevel()
        {
            PrepState prep = PrepWith();
            var entry = new CatalogEntry("Paladin", 1, UnitClass.Paladin, EVERYTHING);

            IReadOnlyList<LadderNode> ladder = UnitLadder.ForRecruit(entry, 8, prep.Bonuses);

            Assert.That(ladder.Select(node => node.State).Take(3), Is.EqualTo(new[] { LadderState.PickOpen, LadderState.Reached, LadderState.Locked }));
            Assert.That(ladder.Skip(3).Select(node => node.State), Is.All.EqualTo(LadderState.Locked));
        }

        [Test]
        public void ARankUpFromAFightGivesTheLevelBeforeAndAfter()
        {
            PrepState prep = PrepWith(RunRules.SECOND_SLOT_LEVEL - 1);
            MoveOk(prep, Bench(0), Board(0, 0));
            OwnedUnit unit = prep.Roster.Get(Board(0, 0));
            unit.AddXp(UnitXp.ToNextRank(unit.Rank) - 1);
            var reports = new List<(Slot, int, int)>();
            prep.OnRankedUp += (slot, before, after) => reports.Add((slot, before, after));

            prep.CompleteFight(FightOutcome.Win);

            Assert.That(reports, Is.EqualTo(new[] { (Board(0, 0), RunRules.SECOND_SLOT_LEVEL - 1, RunRules.SECOND_SLOT_LEVEL) }));
            Assert.That(unit.Slots, Is.EqualTo(2));
        }
    }
}
