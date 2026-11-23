using NUnit.Framework;

namespace Autobattler.Tests
{
    public class VolumeCurveTests
    {
        [Test]
        public void FullVolumeIsZeroDecibels()
        {
            Assert.That(VolumeCurve.ToDecibels(100), Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void HalfVolumeIsAboutMinusSixDecibels()
        {
            Assert.That(VolumeCurve.ToDecibels(50), Is.EqualTo(-6.02f).Within(0.01f));
        }

        [Test]
        public void ZeroIsTheMuteFloor()
        {
            Assert.That(VolumeCurve.ToDecibels(0), Is.EqualTo(VolumeCurve.MUTE_DECIBELS));
        }

        [Test]
        public void TheSmallestAudibleStepIsAboveTheFloor()
        {
            Assert.That(VolumeCurve.ToDecibels(1), Is.GreaterThan(VolumeCurve.MUTE_DECIBELS));
        }

        [Test]
        public void EveryStepIsLouderThanTheOneBefore()
        {
            for (int percent = 1; percent <= 100; percent++)
            {
                Assert.That(VolumeCurve.ToDecibels(percent), Is.GreaterThan(VolumeCurve.ToDecibels(percent - 1)), "at " + percent);
            }
        }

        [Test]
        public void ValuesOutsideTheSliderAreClamped()
        {
            Assert.That(VolumeCurve.ToDecibels(250), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(VolumeCurve.ToDecibels(-5), Is.EqualTo(VolumeCurve.MUTE_DECIBELS));
        }
    }
}
