using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Tests
{
    /// <summary>What the screens show of HP and hearts: every unit's bar starts full, sudden death lowers it as the simulation does, and a refusal for lack of hearts has its text.</summary>
    public class HeartsDisplayTests
    {
        [Test]
        public void EveryUnitsBarStartsFull()
        {
            var display = new UnitDisplayState(1000, 0);

            Assert.AreEqual(1000, display.Hp);
            Assert.AreEqual(1f, display.HpFraction(), 0.0001f);
        }

        [Test]
        public void RefusalsForLackOfHeartsHaveTheirText()
        {
            Assert.AreEqual(GameText.Get("prep.error.not_enough_hearts"), RunMessages.For(RunResult.NotEnoughHearts));
            Assert.IsFalse(RunMessages.For(RunResult.NotEnoughHearts).StartsWith("#"));
        }

        [Test]
        public void AFightEndedBySuddenDeathReplaysToTheSimulationsFinalHp()
        {
            var wall = new UnitDefinition("Wall", 2000, 1);
            var teamA = new TeamSetup(new[] { new UnitPlacement(wall, 1, new Cell(3, 2)) });
            var teamB = new TeamSetup(new[] { new UnitPlacement(wall, 2, new Cell(3, 3)) });

            BattleResult result = BattleEngine.Simulate(3, teamA, teamB);
            var states = new UnitDisplayState[result.Units.Count];
            for (int i = 0; i < states.Length; i++)
            {
                states[i] = new UnitDisplayState(result.Units[i].MaxHp, 0);
            }

            foreach (BattleEvent battleEvent in result.Events)
            {
                if (battleEvent.UnitId != BattleEvent.NO_UNIT)
                {
                    states[battleEvent.UnitId].Apply(battleEvent);
                }
            }

            Assert.That(result.EndTick, Is.GreaterThan(SimulationRules.SUDDEN_DEATH_START_TICKS), "sudden death ends the fight");
            for (int i = 0; i < states.Length; i++)
            {
                Assert.AreEqual(result.Units[i].Hp, states[i].Hp, "HP of unit " + i);
            }
        }
    }
}
