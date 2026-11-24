using NUnit.Framework;
using UnityEngine;

namespace Autobattler.Tests
{
    /// <summary>Checks which frame of a flipbook a time shows, and which way a picture faces.</summary>
    public class EffectTimingTests
    {
        [Test]
        public void AOneShotShowsEachFrameInOrderThenFinishes()
        {
            Assert.AreEqual(0, EffectTiming.FrameAt(0f, 10f, 5, false));
            Assert.AreEqual(0, EffectTiming.FrameAt(0.09f, 10f, 5, false));
            Assert.AreEqual(1, EffectTiming.FrameAt(0.11f, 10f, 5, false));
            Assert.AreEqual(4, EffectTiming.FrameAt(0.49f, 10f, 5, false));
            Assert.AreEqual(EffectTiming.FINISHED, EffectTiming.FrameAt(0.51f, 10f, 5, false));
        }

        [Test]
        public void ALoopWrapsAroundAndNeverFinishes()
        {
            Assert.AreEqual(0, EffectTiming.FrameAt(0.5f, 10f, 5, true));
            Assert.AreEqual(2, EffectTiming.FrameAt(0.72f, 10f, 5, true));
            Assert.AreEqual(3, EffectTiming.FrameAt(100.35f, 10f, 5, true));
        }

        [Test]
        public void TimeBeforeTheStartShowsTheFirstFrame()
        {
            Assert.AreEqual(0, EffectTiming.FrameAt(-0.3f, 10f, 5, false));
            Assert.AreEqual(0, EffectTiming.FrameAt(-0.3f, 10f, 5, true));
        }

        [Test]
        public void ABurstIsNeverTurned()
        {
            EffectTiming.Face(EffectFacing.None, new Vector2(3f, 0f), new Vector2(-3f, 2f), out bool mirror, out float degrees);
            Assert.IsFalse(mirror);
            Assert.AreEqual(0f, degrees);
        }

        [Test]
        public void ASlashMirrorsWhenTheActionComesFromTheRight()
        {
            EffectTiming.Face(EffectFacing.MirrorToSide, new Vector2(2f, 0f), new Vector2(0f, 1f), out bool mirror, out float degrees);
            Assert.IsTrue(mirror);
            Assert.AreEqual(0f, degrees);

            EffectTiming.Face(EffectFacing.MirrorToSide, new Vector2(-2f, 0f), new Vector2(0f, 1f), out mirror, out degrees);
            Assert.IsFalse(mirror);
        }

        [Test]
        public void AStabPointsAtItsTargetFromEitherSide()
        {
            EffectTiming.Face(EffectFacing.AimAtTarget, new Vector2(0f, 0f), new Vector2(1f, 1f), out bool mirror, out float degrees);
            Assert.IsFalse(mirror);
            Assert.AreEqual(45f, degrees, 0.01f);

            EffectTiming.Face(EffectFacing.AimAtTarget, new Vector2(0f, 0f), new Vector2(-1f, 1f), out mirror, out degrees);
            Assert.IsTrue(mirror);
            Assert.AreEqual(-45f, degrees, 0.01f);

            EffectTiming.Face(EffectFacing.AimAtTarget, new Vector2(0f, 0f), new Vector2(-2f, 0f), out mirror, out degrees);
            Assert.IsTrue(mirror);
            Assert.AreEqual(0f, degrees, 0.01f);
        }

        [Test]
        public void NoDistanceMeansNoTurn()
        {
            EffectTiming.Face(EffectFacing.AimAtTarget, new Vector2(1f, 1f), new Vector2(1f, 1f), out bool mirror, out float degrees);
            Assert.IsFalse(mirror);
            Assert.AreEqual(0f, degrees);
        }
    }
}
