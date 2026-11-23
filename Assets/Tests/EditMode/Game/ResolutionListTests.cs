using NUnit.Framework;

namespace Autobattler.Tests
{
    public class ResolutionListTests
    {
        private static readonly ScreenSize FULL_HD = new ScreenSize(1920, 1080);

        [Test]
        public void ARefreshRateRepeatShowsOnce()
        {
            // The screen reports one mode per refresh rate: the same size three times.
            var list = new ResolutionList(new[] { FULL_HD, FULL_HD, FULL_HD, new ScreenSize(1280, 720) }, FULL_HD);

            Assert.That(list.Count, Is.EqualTo(2));
        }

        [Test]
        public void SizesAreListedSmallestFirst()
        {
            var list = new ResolutionList(new[] { FULL_HD, new ScreenSize(1280, 720), new ScreenSize(1920, 1200), new ScreenSize(800, 600) }, FULL_HD);

            Assert.That(list[0], Is.EqualTo(new ScreenSize(800, 600)));
            Assert.That(list[1], Is.EqualTo(new ScreenSize(1280, 720)));
            Assert.That(list[2], Is.EqualTo(FULL_HD));
            Assert.That(list[3], Is.EqualTo(new ScreenSize(1920, 1200)));
        }

        [Test]
        public void TheCurrentSizeIsSelectedByItsIndex()
        {
            var list = new ResolutionList(new[] { new ScreenSize(1280, 720), FULL_HD }, FULL_HD);

            Assert.That(list.IndexOf(FULL_HD), Is.EqualTo(1));
        }

        [Test]
        public void ACurrentSizeTheScreenDoesNotReportIsAddedSoItCanStillBeShownAsSelected()
        {
            var odd = new ScreenSize(1333, 777);
            var list = new ResolutionList(new[] { new ScreenSize(1280, 720), FULL_HD }, odd);

            Assert.That(list.Count, Is.EqualTo(3));
            Assert.That(list.IndexOf(odd), Is.EqualTo(1));
        }

        [Test]
        public void SizesThatCannotBeSetAreLeftOut()
        {
            var list = new ResolutionList(new[] { new ScreenSize(0, 0), new ScreenSize(-1, 600), FULL_HD }, new ScreenSize(0, 0));

            Assert.That(list.Count, Is.EqualTo(1));
            Assert.That(list[0], Is.EqualTo(FULL_HD));
        }

        [Test]
        public void ASizeNotInTheListHasNoIndex()
        {
            var list = new ResolutionList(new[] { FULL_HD }, FULL_HD);

            Assert.That(list.IndexOf(new ScreenSize(640, 480)), Is.EqualTo(-1));
        }
    }
}
