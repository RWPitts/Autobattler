using NUnit.Framework;

namespace Autobattler.Tests
{
    public class SoundThrottleTests
    {
        [Test]
        public void AllowsThreeStartsWithinTheWindowAndRefusesTheFourth()
        {
            var throttle = new SoundThrottle(3, 0.05f);

            Assert.IsTrue(throttle.TryStart(0, 1.00f));
            Assert.IsTrue(throttle.TryStart(0, 1.01f));
            Assert.IsTrue(throttle.TryStart(0, 1.02f));
            Assert.IsFalse(throttle.TryStart(0, 1.03f));
        }

        [Test]
        public void AllowsAnotherStartOnceTheOldestHasLeftTheWindow()
        {
            var throttle = new SoundThrottle(3, 0.05f);
            throttle.TryStart(0, 1.00f);
            throttle.TryStart(0, 1.01f);
            throttle.TryStart(0, 1.02f);

            Assert.IsFalse(throttle.TryStart(0, 1.04f));
            Assert.IsTrue(throttle.TryStart(0, 1.06f));
        }

        [Test]
        public void RefusedStartsDoNotCountAgainstTheWindow()
        {
            var throttle = new SoundThrottle(1, 0.05f);
            Assert.IsTrue(throttle.TryStart(0, 1.00f));
            Assert.IsFalse(throttle.TryStart(0, 1.03f));

            Assert.IsTrue(throttle.TryStart(0, 1.06f));
        }

        [Test]
        public void DifferentSoundsAreCountedSeparately()
        {
            var throttle = new SoundThrottle(1, 0.05f);

            Assert.IsTrue(throttle.TryStart(0, 1f));
            Assert.IsTrue(throttle.TryStart(1, 1f));
            Assert.IsFalse(throttle.TryStart(0, 1f));
        }

        [Test]
        public void ClearForgetsEveryStart()
        {
            var throttle = new SoundThrottle(1, 0.05f);
            throttle.TryStart(0, 1f);
            throttle.Clear();

            Assert.IsTrue(throttle.TryStart(0, 1f));
        }
    }
}
