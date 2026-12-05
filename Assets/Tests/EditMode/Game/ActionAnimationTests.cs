using NUnit.Framework;
using UnityEngine;

namespace Autobattler.Tests
{
    /// <summary>
    /// Checks how the playback clock maps onto an attack or cast clip (its hit moment lands on the event), and how a
    /// shot looks: a bow unit's own arrow or the team-coloured dot.
    /// </summary>
    public class ActionAnimationTests
    {
        // The heroes' Attack clip: 1.833 s long, with its release or blow at 1.0 s.
        private const float CLIP_HIT = 1f;
        private const float CLIP_LENGTH = 1.833f;
        private const float LEAD = 0.3f;
        private const float FOLLOW = 0.3f;
        private const float HIT_TIME = 5f;
        private const float START = HIT_TIME - LEAD;
        private const float TOLERANCE = 0.001f;

        [Test]
        public void BeforeTheLeadTheClipIsNotShown()
        {
            Assert.AreEqual(ActionClipTime.OUTSIDE, ActionClipTime.At(START - 0.05f, START, HIT_TIME, FOLLOW, CLIP_HIT, CLIP_LENGTH));
        }

        [Test]
        public void TheLeadRunsTheClipFromItsStartToItsHitMoment()
        {
            Assert.AreEqual(0f, ActionClipTime.At(START, START, HIT_TIME, FOLLOW, CLIP_HIT, CLIP_LENGTH), TOLERANCE);
            Assert.AreEqual(CLIP_HIT * 0.5f, ActionClipTime.At(START + LEAD * 0.5f, START, HIT_TIME, FOLLOW, CLIP_HIT, CLIP_LENGTH), TOLERANCE);
        }

        [Test]
        public void TheEventShowsTheClipsHitMoment()
        {
            Assert.AreEqual(CLIP_HIT, ActionClipTime.At(HIT_TIME, START, HIT_TIME, FOLLOW, CLIP_HIT, CLIP_LENGTH), TOLERANCE);
        }

        [Test]
        public void TheFollowThroughRunsTheRestOfTheClip()
        {
            float halfway = (CLIP_HIT + CLIP_LENGTH) * 0.5f;
            Assert.AreEqual(halfway, ActionClipTime.At(HIT_TIME + FOLLOW * 0.5f, START, HIT_TIME, FOLLOW, CLIP_HIT, CLIP_LENGTH), TOLERANCE);

            float last = ActionClipTime.At(HIT_TIME + FOLLOW * 0.999f, START, HIT_TIME, FOLLOW, CLIP_HIT, CLIP_LENGTH);
            Assert.That(last, Is.LessThan(CLIP_LENGTH), "The last pose must stay short of the end, where the looping clip wraps.");
            Assert.That(last, Is.GreaterThan(CLIP_LENGTH - 0.01f));
        }

        [Test]
        public void AfterTheFollowThroughTheClipIsNotShown()
        {
            Assert.AreEqual(ActionClipTime.OUTSIDE, ActionClipTime.At(HIT_TIME + FOLLOW + 0.05f, START, HIT_TIME, FOLLOW, CLIP_HIT, CLIP_LENGTH));
        }

        [Test]
        public void AHitRightAfterTheFightStartsHasItsLeadClampedAndRunsTheClipFaster()
        {
            const float earlyHit = 0.1f;
            float start = ActionClipTime.StartTime(earlyHit, LEAD);
            Assert.AreEqual(0f, start);
            Assert.AreEqual(CLIP_HIT * 0.5f, ActionClipTime.At(0.05f, start, earlyHit, FOLLOW, CLIP_HIT, CLIP_LENGTH), TOLERANCE);
            Assert.AreEqual(CLIP_HIT, ActionClipTime.At(earlyHit, start, earlyHit, FOLLOW, CLIP_HIT, CLIP_LENGTH), TOLERANCE);
        }

        [Test]
        public void AHitAtTheFightsFirstMomentShowsTheHitMomentAtOnce()
        {
            Assert.AreEqual(CLIP_HIT, ActionClipTime.At(0f, 0f, 0f, FOLLOW, CLIP_HIT, CLIP_LENGTH), TOLERANCE);
        }

        [Test]
        public void ALaterHitOpensItsWindowOneLeadEarlier()
        {
            Assert.AreEqual(START, ActionClipTime.StartTime(HIT_TIME, LEAD), TOLERANCE);
        }

        [Test]
        public void AShooterWithItsOwnArrowFliesItUntintedAtItsOwnScale()
        {
            Sprite arrow = MakeSprite();
            Sprite dot = MakeSprite();
            var arrowScale = new Vector3(0.4f, 0.4f, 1f);

            ShotLook look = ShotLook.For(arrow, arrowScale, Color.red, dot, 0.25f);

            Assert.AreSame(arrow, look.Sprite);
            Assert.AreEqual(Color.white, look.Color);
            Assert.AreEqual(arrowScale, look.Scale);
            Assert.IsTrue(look.PointsAlongFlight);
        }

        [Test]
        public void AShooterWithoutItsOwnArrowFliesTheTeamColouredDot()
        {
            Sprite dot = MakeSprite();

            ShotLook look = ShotLook.For(null, Vector3.one, Color.red, dot, 0.25f);

            Assert.AreSame(dot, look.Sprite);
            Assert.AreEqual(Color.red, look.Color);
            Assert.AreEqual(new Vector3(0.25f, 0.25f, 1f), look.Scale);
            Assert.IsFalse(look.PointsAlongFlight);
        }

        [Test]
        public void AnArrowPointsAtItsTargetEitherWay()
        {
            Quaternion right = ShotLook.RotationAlong(Vector3.zero, new Vector3(3f, 0f, 0f), out bool rightFlipped);
            Assert.AreEqual(0f, Quaternion.Angle(right, Quaternion.identity), 0.01f);
            Assert.IsFalse(rightFlipped);

            Quaternion left = ShotLook.RotationAlong(Vector3.zero, new Vector3(-3f, 0f, 0f), out bool leftFlipped);
            Assert.AreEqual(Vector3.left.x, (left * Vector3.right).x, 0.001f, "A mirrored (enemy-side) archer's arrow still points at its target.");
            Assert.IsTrue(leftFlipped, "A leftward arrow is flipped so it is not drawn upside down.");

            Quaternion upRight = ShotLook.RotationAlong(Vector3.zero, new Vector3(1f, 1f, 0f), out _);
            Assert.AreEqual(45f, upRight.eulerAngles.z, 0.01f);
        }

        private static Sprite MakeSprite()
        {
            var texture = new Texture2D(4, 4);
            return Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
        }
    }
}
