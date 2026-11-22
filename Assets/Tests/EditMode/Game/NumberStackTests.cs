using NUnit.Framework;

namespace Autobattler.Tests
{
    public class NumberStackTests
    {
        private const float DELTA = 1e-5f;

        private static NumberStack NewStack(int maxLines = 3)
        {
            return new NumberStack(maxLines, 1f, 0.4f);
        }

        [Test]
        public void TheFirstNumberStartsAtTheBase()
        {
            Assert.AreEqual(0f, NewStack().Claim(new object(), 0f, 0.3f).Offset, DELTA);
        }

        [Test]
        public void ANumberRightAfterAnotherStartsOneLineHigher()
        {
            var stack = NewStack();
            var unit = new object();
            stack.Claim(unit, 0f, 0.3f);

            Assert.AreEqual(0.3f, stack.Claim(unit, 0f, 0.3f).Offset, DELTA);
        }

        [Test]
        public void TheNewNumberCountsHowFarTheOlderOneHasRisen()
        {
            var stack = NewStack();
            var unit = new object();
            stack.Claim(unit, 0f, 0.3f);

            // Half-way through its life the first number has risen 0.75 of 0.4 = 0.3, so one line above it is 0.6.
            Assert.AreEqual(0.6f, stack.Claim(unit, 0.5f, 0.3f).Offset, DELTA);
        }

        [Test]
        public void TheStackWrapsBackToTheBaseAfterTheMaximumLines()
        {
            var stack = NewStack(3);
            var unit = new object();

            Assert.AreEqual(0f, stack.Claim(unit, 0f, 0.3f).Offset, DELTA);
            Assert.AreEqual(0.3f, stack.Claim(unit, 0f, 0.3f).Offset, DELTA);
            Assert.AreEqual(0.6f, stack.Claim(unit, 0f, 0.3f).Offset, DELTA);
            Assert.AreEqual(0f, stack.Claim(unit, 0f, 0.3f).Offset, DELTA);
            Assert.AreEqual(0.3f, stack.Claim(unit, 0f, 0.3f).Offset, DELTA);
        }

        [Test]
        public void NumbersThatHaveFadedNoLongerCount()
        {
            var stack = NewStack();
            var unit = new object();
            stack.Claim(unit, 0f, 0.3f);
            stack.Claim(unit, 0.1f, 0.3f);

            Assert.AreEqual(0f, stack.Claim(unit, 1.2f, 0.3f).Offset, DELTA);
        }

        [Test]
        public void ANumberThatWasExtendedKeepsCountingAndHasFullyRisen()
        {
            var stack = NewStack();
            var unit = new object();
            StackSlot first = stack.Claim(unit, 0f, 0.3f);
            stack.Extend(first, 0.8f);

            // At 1.2 the first number is past its own lifetime but was extended to 1.8, and it has stopped rising at 0.4.
            Assert.AreEqual(0.4f + 0.3f, stack.Claim(unit, 1.2f, 0.3f).Offset, DELTA);
        }

        [Test]
        public void DifferentUnitsStackSeparately()
        {
            var stack = NewStack();
            var first = new object();
            var second = new object();
            stack.Claim(first, 0f, 0.3f);

            Assert.AreEqual(0f, stack.Claim(second, 0f, 0.3f).Offset, DELTA);
            Assert.AreEqual(0.3f, stack.Claim(first, 0f, 0.3f).Offset, DELTA);
        }

        [Test]
        public void BiggerNumbersGetMoreRoom()
        {
            var stack = NewStack();
            var unit = new object();
            stack.Claim(unit, 0f, 0.3f);

            Assert.AreEqual((0.3f + 0.45f) / 2f, stack.Claim(unit, 0f, 0.45f).Offset, DELTA);
        }

        [Test]
        public void ClearForgetsEveryNumber()
        {
            var stack = NewStack();
            var unit = new object();
            stack.Claim(unit, 0f, 0.3f);
            stack.Clear();

            Assert.AreEqual(0f, stack.Claim(unit, 0f, 0.3f).Offset, DELTA);
        }
    }
}
