using NUnit.Framework;
using UnityEngine;

namespace Autobattler.Tests
{
    public sealed class DiceThrowPathTests
    {
        private const float DIE_SIZE = 140f;
        private const int SAMPLES = 400;
        private static readonly Rect felt = new Rect(0f, 0f, 552f, 424f);
        private static readonly Vector2 start = new Vector2(552f, 0f);
        private static readonly Vector2 rest = new Vector2(278f, 322f);

        [Test]
        public void TheDiesBoxNeverLeavesTheFelt([Values(0, 1, 2, 3)] int bounces, [Values(1, 7, 42, 1234)] int seed)
        {
            DiceThrowPath path = PathOf(bounces, seed);
            float half = DIE_SIZE * 0.5f;
            for (int i = 0; i <= SAMPLES; i++)
            {
                Vector2 centre = path.Sample(i / (float)SAMPLES).Position;
                Assert.That(centre.x - half, Is.GreaterThanOrEqualTo(felt.xMin - 0.01f), "left at sample " + i);
                Assert.That(centre.x + half, Is.LessThanOrEqualTo(felt.xMax + 0.01f), "right at sample " + i);
                Assert.That(centre.y - half, Is.GreaterThanOrEqualTo(felt.yMin - 0.01f), "top at sample " + i);
                Assert.That(centre.y + half, Is.LessThanOrEqualTo(felt.yMax + 0.01f), "bottom at sample " + i);
            }
        }

        [Test]
        public void TheFlightEndsOnTheRestSpotUprightAndOnTheFelt([Values(0, 1, 2, 3)] int bounces)
        {
            DiceThrowPath.Pose end = PathOf(bounces, 5).Sample(1f);
            Assert.That(end.Position, Is.EqualTo(rest));
            Assert.That(end.Rotation, Is.EqualTo(0f));
            Assert.That(end.Height, Is.EqualTo(0f));
        }

        [Test]
        public void TheDieHitsAsManyWallsAsAsked([Values(0, 1, 2, 3)] int bounces)
        {
            Assert.That(PathOf(bounces, 9).Bounces.Count, Is.EqualTo(bounces));
        }

        [Test]
        public void TheDieStartsHighAndTouchesTheFeltAtEachWallItHits([Values(1, 2, 3)] int bounces)
        {
            DiceThrowPath path = PathOf(bounces, 11);
            Assert.That(path.Sample(0f).Height, Is.EqualTo(1f));
            float previous = 0f;
            foreach (DiceThrowPath.Bounce bounce in path.Bounces)
            {
                Assert.That(bounce.Time, Is.GreaterThan(previous).And.LessThan(1f));
                Assert.That(path.Sample(bounce.Time).Height, Is.EqualTo(0f).Within(0.001f));
                Vector2 centre = path.Sample(bounce.Time).Position;
                Assert.That(Vector2.Distance(centre, bounce.Point), Is.EqualTo(DIE_SIZE * 0.5f).Within(0.01f), "the bounce is on the felt's edge, against the die");
                previous = bounce.Time;
            }
        }

        [Test]
        public void TheDieSlowsDown()
        {
            DiceThrowPath path = PathOf(2, 3);
            float early = Vector2.Distance(path.Sample(0f).Position, path.Sample(0.05f).Position);
            float late = Vector2.Distance(path.Sample(0.95f).Position, path.Sample(1f).Position);
            Assert.That(late, Is.LessThan(early));
        }

        [Test]
        public void TheSameSeedGivesTheSameFlight()
        {
            DiceThrowPath first = PathOf(3, 77);
            DiceThrowPath second = PathOf(3, 77);
            for (int i = 0; i <= 20; i++)
            {
                DiceThrowPath.Pose a = first.Sample(i / 20f);
                DiceThrowPath.Pose b = second.Sample(i / 20f);
                Assert.That(b.Position, Is.EqualTo(a.Position));
                Assert.That(b.Rotation, Is.EqualTo(a.Rotation));
                Assert.That(b.Height, Is.EqualTo(a.Height));
            }
        }

        [Test]
        public void ADifferentSeedGivesADifferentFlight()
        {
            DiceThrowPath first = PathOf(2, 77);
            DiceThrowPath second = PathOf(2, 78);
            bool differs = false;
            for (int i = 0; i <= 20; i++)
            {
                differs |= first.Sample(i / 20f).Position != second.Sample(i / 20f).Position;
            }

            Assert.That(differs, Is.True);
        }

        private static DiceThrowPath PathOf(int bounces, int seed)
        {
            return new DiceThrowPath(felt, DIE_SIZE, start, rest, bounces, 720f, new System.Random(seed));
        }
    }
}
