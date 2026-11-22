using NUnit.Framework;

namespace Autobattler.Tests
{
    public class NumberMergerTests
    {
        private static NumberMerger NewMerger()
        {
            return new NumberMerger(0.3f, 1f);
        }

        [Test]
        public void AHitInsideTheWindowJoinsTheRunningNumber()
        {
            NumberMerger merger = NewMerger();
            var unit = new object();

            MergeResult first = merger.Add(unit, NumberKind.Damage, 10, false, 0f);
            MergeResult second = merger.Add(unit, NumberKind.Damage, 5, false, 0.2f);

            Assert.IsTrue(first.IsNew);
            Assert.IsFalse(second.IsNew);
            Assert.AreSame(first.Number, second.Number);
            Assert.AreEqual(15, second.Number.Total);
        }

        [Test]
        public void AHitAfterAGapStartsANewNumber()
        {
            NumberMerger merger = NewMerger();
            var unit = new object();
            MergeResult first = merger.Add(unit, NumberKind.Damage, 10, false, 0f);

            MergeResult second = merger.Add(unit, NumberKind.Damage, 5, false, 0.4f);

            Assert.IsTrue(second.IsNew);
            Assert.AreNotSame(first.Number, second.Number);
            Assert.AreEqual(5, second.Number.Total);
            Assert.AreEqual(10, first.Number.Total);
        }

        [Test]
        public void TheWindowIsMeasuredFromTheLastHitSoASteadyStreamKeepsMerging()
        {
            NumberMerger merger = NewMerger();
            var unit = new object();

            merger.Add(unit, NumberKind.Damage, 1, false, 0f);
            merger.Add(unit, NumberKind.Damage, 1, false, 0.25f);
            MergeResult third = merger.Add(unit, NumberKind.Damage, 1, false, 0.5f);

            Assert.IsFalse(third.IsNew);
            Assert.AreEqual(3, third.Number.Total);
        }

        [Test]
        public void ARunningNumberStopsTakingHitsAfterTheMaximumRunningTime()
        {
            NumberMerger merger = NewMerger();
            var unit = new object();
            MergeResult first = merger.Add(unit, NumberKind.Damage, 1, false, 0f);
            for (float time = 0.2f; time < 0.9f; time += 0.2f)
            {
                Assert.IsFalse(merger.Add(unit, NumberKind.Damage, 1, false, time).IsNew);
            }

            // 0.25 after the last hit (inside the window), but 1.05 after the number first appeared.
            MergeResult late = merger.Add(unit, NumberKind.Damage, 1, false, 1.05f);

            Assert.IsTrue(late.IsNew);
            Assert.AreNotSame(first.Number, late.Number);
            Assert.AreEqual(1, late.Number.Total);
            Assert.AreEqual(5, first.Number.Total);
        }

        [Test]
        public void ANewNumberAfterTheMaximumTimeCanTakeHitsAgain()
        {
            NumberMerger merger = NewMerger();
            var unit = new object();
            merger.Add(unit, NumberKind.Damage, 1, false, 0f);
            merger.Add(unit, NumberKind.Damage, 1, false, 0.2f);
            merger.Add(unit, NumberKind.Damage, 1, false, 0.4f);
            merger.Add(unit, NumberKind.Damage, 1, false, 0.6f);
            merger.Add(unit, NumberKind.Damage, 1, false, 0.8f);
            MergeResult fresh = merger.Add(unit, NumberKind.Damage, 1, false, 1.05f);

            MergeResult next = merger.Add(unit, NumberKind.Damage, 1, false, 1.2f);

            Assert.IsFalse(next.IsNew);
            Assert.AreSame(fresh.Number, next.Number);
            Assert.AreEqual(2, next.Number.Total);
        }

        [Test]
        public void CritsNeverMerge()
        {
            NumberMerger merger = NewMerger();
            var unit = new object();

            MergeResult first = merger.Add(unit, NumberKind.Damage, 30, true, 0f);
            MergeResult second = merger.Add(unit, NumberKind.Damage, 40, true, 0.1f);

            Assert.IsTrue(first.IsNew);
            Assert.IsTrue(second.IsNew);
            Assert.AreNotSame(first.Number, second.Number);
            Assert.AreEqual(30, first.Number.Total);
            Assert.AreEqual(40, second.Number.Total);
        }

        [Test]
        public void ACritNeitherJoinsNorBreaksARunningNumber()
        {
            NumberMerger merger = NewMerger();
            var unit = new object();
            MergeResult running = merger.Add(unit, NumberKind.Damage, 10, false, 0f);

            MergeResult crit = merger.Add(unit, NumberKind.Damage, 50, true, 0.1f);
            MergeResult after = merger.Add(unit, NumberKind.Damage, 5, false, 0.2f);

            Assert.IsTrue(crit.IsNew);
            Assert.AreEqual(50, crit.Number.Total);
            Assert.AreSame(running.Number, after.Number);
            Assert.AreEqual(15, after.Number.Total);
        }

        [Test]
        public void HealsRunSeparatelyFromDamage()
        {
            NumberMerger merger = NewMerger();
            var unit = new object();
            MergeResult damage = merger.Add(unit, NumberKind.Damage, 20, false, 0f);

            MergeResult heal = merger.Add(unit, NumberKind.Heal, 100, false, 0.1f);
            MergeResult moreDamage = merger.Add(unit, NumberKind.Damage, 5, false, 0.2f);
            MergeResult moreHeal = merger.Add(unit, NumberKind.Heal, 50, false, 0.25f);

            Assert.IsTrue(heal.IsNew);
            Assert.AreNotSame(damage.Number, heal.Number);
            Assert.AreSame(damage.Number, moreDamage.Number);
            Assert.AreEqual(25, moreDamage.Number.Total);
            Assert.AreSame(heal.Number, moreHeal.Number);
            Assert.AreEqual(150, moreHeal.Number.Total);
        }

        [Test]
        public void DifferentUnitsDoNotMerge()
        {
            NumberMerger merger = NewMerger();
            MergeResult first = merger.Add(new object(), NumberKind.Damage, 10, false, 0f);

            MergeResult second = merger.Add(new object(), NumberKind.Damage, 10, false, 0.1f);

            Assert.IsTrue(second.IsNew);
            Assert.AreNotSame(first.Number, second.Number);
        }

        [Test]
        public void ClearForgetsRunningNumbers()
        {
            NumberMerger merger = NewMerger();
            var unit = new object();
            merger.Add(unit, NumberKind.Damage, 10, false, 0f);
            merger.Clear();

            Assert.IsTrue(merger.Add(unit, NumberKind.Damage, 10, false, 0.1f).IsNew);
        }
    }
}
