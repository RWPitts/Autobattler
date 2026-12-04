using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    public class ReleaseTests
    {
        [Test]
        public void ReleasingAClaimedUnitGivesNothingAndEmptiesTheSlot()
        {
            PrepState prep = NewPrep(tier: 3, gold: 10);
            Assert.That(prep.ClaimFace(0), Is.EqualTo(PrepResult.Ok));
            int version = prep.Version;

            Assert.That(prep.ReleaseUnit(Bench(0)), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Gold, Is.EqualTo(10));
            Assert.That(prep.Roster.Get(Bench(0)), Is.Null);
            Assert.That(prep.Version, Is.EqualTo(version + 1));
        }

        [Test]
        public void ABoardUnitCanBeReleased()
        {
            PrepState prep = NewPrep(tier: 2, gold: 10);
            prep.ClaimFace(0);
            MoveOk(prep, Bench(0), Board(3, 1));
            Assert.That(prep.Roster.BoardCount, Is.EqualTo(1));

            Assert.That(prep.ReleaseUnit(Board(3, 1)), Is.EqualTo(PrepResult.Ok));

            Assert.That(prep.Gold, Is.EqualTo(10));
            Assert.That(prep.Roster.BoardCount, Is.EqualTo(0));
        }

        [Test]
        public void ReleasingFromAnEmptySlotFails()
        {
            PrepState prep = NewPrep(gold: 5);
            int version = prep.Version;

            Assert.That(prep.ReleaseUnit(Bench(0)), Is.EqualTo(PrepResult.EmptySlot));
            Assert.That(prep.ReleaseUnit(Board(0, 0)), Is.EqualTo(PrepResult.EmptySlot));

            Assert.That(prep.Gold, Is.EqualTo(5));
            Assert.That(prep.Version, Is.EqualTo(version));
        }

        [Test]
        public void ReleasingFromANonexistentSlotFails()
        {
            PrepState prep = NewPrep();

            Assert.That(prep.ReleaseUnit(Bench(8)), Is.EqualTo(PrepResult.InvalidBenchSlot));
            Assert.That(prep.ReleaseUnit(Bench(-1)), Is.EqualTo(PrepResult.InvalidBenchSlot));
            Assert.That(prep.ReleaseUnit(Board(0, 3)), Is.EqualTo(PrepResult.InvalidCell));
            Assert.That(prep.ReleaseUnit(Board(7, 0)), Is.EqualTo(PrepResult.InvalidCell));
        }
    }
}
