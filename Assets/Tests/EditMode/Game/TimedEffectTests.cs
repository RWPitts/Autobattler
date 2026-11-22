using NUnit.Framework;

namespace Autobattler.Tests
{
    public class TimedEffectTests
    {
        [Test]
        public void IsInactiveUntilBegun()
        {
            var effect = new TimedEffect();

            Assert.AreEqual(-1f, effect.Progress(1f));
            Assert.AreEqual(0f, effect.Arc(1f));
            Assert.AreEqual(0f, effect.FadeOut(1f));
        }

        [Test]
        public void ProgressRunsFromZeroToOneOverItsSeconds()
        {
            var effect = new TimedEffect();
            effect.Begin(2f, 0.5f);

            Assert.AreEqual(0f, effect.Progress(2f), 1e-5f);
            Assert.AreEqual(0.5f, effect.Progress(2.25f), 1e-5f);
            Assert.AreEqual(1f, effect.Progress(2.5f), 1e-5f);
        }

        [Test]
        public void IsInactiveBeforeItStartsAndAfterItEnds()
        {
            var effect = new TimedEffect();
            effect.Begin(2f, 0.5f);

            Assert.AreEqual(-1f, effect.Progress(1.9f));
            Assert.AreEqual(-1f, effect.Progress(2.6f));
            Assert.AreEqual(0f, effect.Arc(2.6f));
        }

        [Test]
        public void ArcPeaksInTheMiddleAndFadeOutFallsFromOne()
        {
            var effect = new TimedEffect();
            effect.Begin(0f, 1f);

            Assert.AreEqual(0f, effect.Arc(0f), 1e-5f);
            Assert.AreEqual(1f, effect.Arc(0.5f), 1e-5f);
            Assert.AreEqual(0f, effect.Arc(1f), 1e-5f);
            Assert.AreEqual(1f, effect.FadeOut(0f), 1e-5f);
            Assert.AreEqual(0.25f, effect.FadeOut(0.75f), 1e-5f);
        }

        [Test]
        public void CancelStopsItAndBeginRestartsIt()
        {
            var effect = new TimedEffect();
            effect.Begin(0f, 1f);
            effect.Cancel();
            Assert.AreEqual(-1f, effect.Progress(0.5f));

            effect.Begin(0f, 1f);
            Assert.AreEqual(0.5f, effect.Progress(0.5f), 1e-5f);
        }
    }
}
