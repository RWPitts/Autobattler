using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Tests
{
    /// <summary>What the screens show of hearts and wounds: a Wounded unit's bar starts at half, and a refusal for lack of hearts has its text.</summary>
    public class HeartsDisplayTests
    {
        [Test]
        public void AWoundedUnitsBarStartsAtHalfAndAnotherUnitsAtFull()
        {
            var healthy = new UnitDisplayState(1000, 0);
            var wounded = new UnitDisplayState(1000, 0, true);

            Assert.AreEqual(1000, healthy.Hp);
            Assert.AreEqual(500, wounded.Hp);
            Assert.AreEqual(0.5f, wounded.HpFraction(), 0.0001f);
        }

        [Test]
        public void AWoundedUnitOfOneHpStillShowsOne()
        {
            Assert.AreEqual(1, new UnitDisplayState(1, 0, true).Hp);
        }

        [Test]
        public void RefusalsForLackOfHeartsHaveTheirText()
        {
            Assert.AreEqual(GameText.Get("prep.error.not_enough_hearts"), RunMessages.For(RunResult.NotEnoughHearts));
            Assert.IsFalse(RunMessages.For(RunResult.NotEnoughHearts).StartsWith("#"));
        }

        [Test]
        public void StartingAFightWoundedLeavesTheDisplayAndTheSimulationAgreeing()
        {
            var definition = new UnitDefinition("Test", 301, 1);
            var placement = new UnitPlacement(definition, 2, new Cell(0, 0), null, true);
            int maxHp = SimulationRules.ScaleByRank(definition.MaxHp, 2);

            var display = new UnitDisplayState(maxHp, 0, placement.IsWounded);

            Assert.AreEqual(SimulationRules.WoundedStartHp(maxHp), display.Hp);
        }
    }
}
