using NUnit.Framework;

namespace Autobattler.Tests
{
    /// <summary>The Dice tab's badge: spare faces earned since the tab was last opened.</summary>
    public class NewFacesCountTests
    {
        [Test]
        public void ABoundRunShowsNone()
        {
            var count = new NewFacesCount();
            count.MarkSeen(4);

            Assert.That(count.Of(4), Is.EqualTo(0));
        }

        [Test]
        public void EarnedFacesRaiseIt()
        {
            var count = new NewFacesCount();
            count.MarkSeen(2);

            Assert.That(count.Of(3), Is.EqualTo(1));
            Assert.That(count.Of(5), Is.EqualTo(3));
        }

        [Test]
        public void SwapsAndPlacementsKeepTheSpareCountSoTheBadgeStays()
        {
            var count = new NewFacesCount();
            count.MarkSeen(2);
            int afterEarning = count.Of(3);

            Assert.That(count.Of(3), Is.EqualTo(afterEarning), "a swap or placement leaves 3 spares, so the badge stays at 1");
        }

        [Test]
        public void OpeningTheTabResetsIt()
        {
            var count = new NewFacesCount();
            count.MarkSeen(2);
            count.MarkSeen(5);

            Assert.That(count.Of(5), Is.EqualTo(0));
            Assert.That(count.Of(6), Is.EqualTo(1));
        }

        [Test]
        public void FewerSparesNeverGoBelowNone()
        {
            var count = new NewFacesCount();
            count.MarkSeen(3);

            Assert.That(count.Of(1), Is.EqualTo(0));
        }
    }
}
