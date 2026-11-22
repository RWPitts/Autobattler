using NUnit.Framework;

namespace Autobattler.Simulation.Tests
{
    /// <summary>Reference values come from a Python port of mulberry32 with 32-bit masking.</summary>
    public class SeededRandomTests
    {
        [TestCase(0, new uint[] { 1144304738, 1416247, 958946056, 627933444, 2007157716, 2340967985 })]
        [TestCase(1, new uint[] { 2693262067, 11749833, 2265367787, 4213581821, 4159151403, 1207330352 })]
        [TestCase(42, new uint[] { 2581720956, 1925393290, 3661312704, 2876485805, 750819978, 2261697747 })]
        [TestCase(-559038737, new uint[] { 4043151706, 1147597007, 3315858022, 1538288752, 2042435954, 3600176436 })]
        [TestCase(2147483647, new uint[] { 1842962257, 546041740, 1654754255, 1702490205, 513796057, 4093909556 })]
        public void NextUIntMatchesReference(int seed, uint[] expected)
        {
            var random = new SeededRandom(seed);

            foreach (uint value in expected)
            {
                Assert.That(random.NextUInt(), Is.EqualTo(value));
            }
        }

        [TestCase(42, 6, new[] { 3, 2, 5, 4, 1, 3, 1, 3 })]
        [TestCase(42, 100, new[] { 60, 44, 85, 66, 17, 52, 27, 62 })]
        [TestCase(-7, 1000000, new[] { 433067, 325395, 544269, 480189, 48719, 41189, 267963, 206198 })]
        [TestCase(12345, 1, new[] { 0, 0, 0, 0, 0, 0, 0, 0 })]
        [TestCase(2024, 7, new[] { 5, 4, 4, 4, 3, 4, 2, 1 })]
        public void NextIntMatchesReference(int seed, int max, int[] expected)
        {
            var random = new SeededRandom(seed);

            foreach (int value in expected)
            {
                Assert.That(random.NextInt(max), Is.EqualTo(value));
            }
        }

        [Test]
        public void SameSeedGivesTheSameSequence()
        {
            var first = new SeededRandom(99);
            var second = new SeededRandom(99);

            for (int i = 0; i < 100; i++)
            {
                Assert.That(second.NextUInt(), Is.EqualTo(first.NextUInt()));
            }
        }

        [TestCase(2024)]
        [TestCase(-1)]
        [TestCase(int.MinValue)]
        public void ARestoredStateContinuesTheSequence(int seed)
        {
            var original = new SeededRandom(seed);
            for (int i = 0; i < 17; i++)
            {
                original.NextUInt();
            }

            SeededRandom restored = SeededRandom.FromState(original.State);

            for (int i = 0; i < 100; i++)
            {
                Assert.That(restored.NextUInt(), Is.EqualTo(original.NextUInt()));
            }
        }

        [Test]
        public void NextIntStaysBelowTheMaximum()
        {
            var random = new SeededRandom(7);

            for (int i = 0; i < 1000; i++)
            {
                int value = random.NextInt(13);
                Assert.That(value, Is.InRange(0, 12));
            }
        }
    }
}
