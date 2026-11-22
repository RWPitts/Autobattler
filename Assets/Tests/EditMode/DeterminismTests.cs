using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    public class DeterminismTests
    {
        private const int TEAM_SIZE = 6;

        [Test]
        public void SameSeedAndTeamsGiveAnIdenticalEventList()
        {
            var random = new SeededRandom(5);
            TeamSetup teamA = RandomTeam(random, 0, TEAM_SIZE);
            TeamSetup teamB = RandomTeam(random, SimulationRules.ROWS_PER_TEAM, TEAM_SIZE);

            BattleResult first = Fight(teamA, teamB, 1234);
            Fight(RandomTeam(random, 0, TEAM_SIZE), RandomTeam(random, SimulationRules.ROWS_PER_TEAM, TEAM_SIZE), 99);
            BattleResult second = Fight(teamA, teamB, 1234);

            Assert.That(first.Events.Count, Is.GreaterThan(100), "a real fight, not an empty one");
            Assert.That(EventHash.Compute(second.Events), Is.EqualTo(EventHash.Compute(first.Events)));
            Assert.That(second.Winner, Is.EqualTo(first.Winner));
            Assert.That(second.EndTick, Is.EqualTo(first.EndTick));
        }

        [Test]
        public void ManyRandomFightsReplayIdentically()
        {
            var random = new SeededRandom(77);
            for (int fight = 0; fight < 25; fight++)
            {
                TeamSetup teamA = RandomTeam(random, 0, 1 + random.NextInt(TEAM_SIZE));
                TeamSetup teamB = RandomTeam(random, SimulationRules.ROWS_PER_TEAM, 1 + random.NextInt(TEAM_SIZE));

                uint hash = EventHash.Compute(Fight(teamA, teamB, fight).Events);

                Assert.That(EventHash.Compute(Fight(teamA, teamB, fight).Events), Is.EqualTo(hash), "fight " + fight);
            }
        }

        [Test]
        public void ADifferentFormationChangesTheFight()
        {
            var random = new SeededRandom(5);
            TeamSetup teamA = RandomTeam(random, 0, TEAM_SIZE);
            TeamSetup teamB = RandomTeam(random, SimulationRules.ROWS_PER_TEAM, TEAM_SIZE);
            TeamSetup otherB = RandomTeam(random, SimulationRules.ROWS_PER_TEAM, TEAM_SIZE);

            Assert.That(EventHash.Compute(Fight(teamA, otherB).Events), Is.Not.EqualTo(EventHash.Compute(Fight(teamA, teamB).Events)));
        }

        [Test]
        public void MirrorMatchesEndInADrawWithMirroredEvents()
        {
            var random = new SeededRandom(31);
            for (int formation = 0; formation < 12; formation++)
            {
                TeamSetup teamA = RandomTeam(random, 0, TEAM_SIZE);
                TeamSetup teamB = Mirror(teamA);

                BattleResult result = Fight(teamA, teamB, formation);

                Assert.That(result.Winner, Is.EqualTo(BattleWinner.Draw), "formation " + formation);
                Assert.That(result.Events.Count, Is.GreaterThan(50));
                CollectionAssert.AreEqual(
                    result.Events.Select(e => Describe(e, e.UnitId, e.OtherUnitId, e.From, e.To)).OrderBy(s => s, StringComparer.Ordinal).ToList(),
                    result.Events.Select(e => DescribeMirrored(e, TEAM_SIZE)).OrderBy(s => s, StringComparer.Ordinal).ToList(),
                    "formation " + formation + ": every event has a mirrored twin");
            }
        }

        [Test]
        public void ThousandSixVersusSixFightsFinishInUnderFiveSeconds()
        {
            var random = new SeededRandom(2025);
            var matchups = new List<(TeamSetup, TeamSetup)>();
            for (int i = 0; i < 1010; i++)
            {
                matchups.Add((RandomTeam(random, 0, TEAM_SIZE), RandomTeam(random, SimulationRules.ROWS_PER_TEAM, TEAM_SIZE)));
            }

            for (int i = 0; i < 10; i++)
            {
                Fight(matchups[i].Item1, matchups[i].Item2, i);
            }

            var stopwatch = Stopwatch.StartNew();
            int events = 0;
            for (int i = 10; i < matchups.Count; i++)
            {
                events += Fight(matchups[i].Item1, matchups[i].Item2, i).Events.Count;
            }

            stopwatch.Stop();
            TestContext.WriteLine("1000 fights: " + stopwatch.ElapsedMilliseconds + " ms, " + events + " events");
            Assert.That(stopwatch.ElapsedMilliseconds, Is.LessThan(5000));
        }

        private static string DescribeMirrored(BattleEvent e, int teamSize)
        {
            int MirrorUnit(int id) => id < 0 ? id : (id < teamSize ? id + teamSize : id - teamSize);
            Cell from = e.Type == BattleEventType.Moved ? MirrorCell(e.From) : e.From;
            Cell to = e.Type == BattleEventType.Moved ? MirrorCell(e.To) : e.To;
            return Describe(e, MirrorUnit(e.UnitId), MirrorUnit(e.OtherUnitId), from, to);
        }

        private static string Describe(BattleEvent e, int unitId, int otherUnitId, Cell from, Cell to)
        {
            return string.Join("|", e.Tick, e.Type, unitId, otherUnitId, e.Amount, e.IsCrit, e.DamageType, e.Status, from, to, e.Winner);
        }
    }
}
