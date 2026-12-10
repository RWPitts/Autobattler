using System;
using System.Collections.Generic;
using Autobattler.Simulation;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    public class TeamSetupTests
    {
        private static Dictionary<string, UnitDefinition> Definitions()
        {
            var definitions = new Dictionary<string, UnitDefinition>();
            for (int i = 0; i < RunRules.CLASS_COUNT; i++)
            {
                string id = ((UnitClass)i).ToString();
                definitions[id] = new UnitDefinition(id, 100, 10);
            }

            return definitions;
        }

        [Test]
        public void TheBoardBecomesTeamAWithRanksAndCellsKept()
        {
            PrepState prep = NewPrep();
            string a = UnitId(prep, 0);
            string b = UnitId(prep, 1);
            string c = UnitId(prep, 2);
            RecruitUnits(prep, a, 2);
            prep.TrainUnit(Bench(1), Bench(0));
            RecruitUnits(prep, b, 1);
            RecruitUnits(prep, c, 1);
            MoveOk(prep, Bench(0), Board(4, 1));
            MoveOk(prep, Bench(1), Board(2, 2));
            Dictionary<string, UnitDefinition> definitions = Definitions();
            var asked = new List<string>();

            TeamSetup team = prep.BuildTeam((id, form) =>
            {
                asked.Add(id);
                return definitions[id];
            });

            Assert.That(team.Placements.Count, Is.EqualTo(2));
            Assert.That(team.Placements[0].Definition, Is.SameAs(definitions[a]));
            Assert.That(team.Placements[0].Rank, Is.EqualTo(2), "a recruit at the Act's starting level, trained once");
            Assert.That(team.Placements[0].Cell, Is.EqualTo(new Cell(4, 1)));
            Assert.That(team.Placements[1].Definition, Is.SameAs(definitions[b]));
            Assert.That(team.Placements[1].Rank, Is.EqualTo(1));
            Assert.That(team.Placements[1].Cell, Is.EqualTo(new Cell(2, 2)));
            Assert.That(asked, Is.EqualTo(new[] { a, b }), "benched units are left out");
        }

        [Test]
        public void PlacementsRunRowByRowThenColumnByColumn()
        {
            PrepState prep = NewPrep();
            for (int i = 0; i < 3; i++)
            {
                RecruitUnits(prep, UnitId(prep, i), 1);
            }

            MoveOk(prep, Bench(0), Board(5, 2));
            MoveOk(prep, Bench(1), Board(6, 0));
            MoveOk(prep, Bench(2), Board(1, 0));
            Dictionary<string, UnitDefinition> definitions = Definitions();

            TeamSetup team = prep.BuildTeam((id, form) => definitions[id]);

            Assert.That(team.Placements[0].Cell, Is.EqualTo(new Cell(1, 0)));
            Assert.That(team.Placements[1].Cell, Is.EqualTo(new Cell(6, 0)));
            Assert.That(team.Placements[2].Cell, Is.EqualTo(new Cell(5, 2)));
        }

        [Test]
        public void AnEmptyBoardGivesAnEmptyTeam()
        {
            PrepState prep = NewPrep();
            RecruitUnits(prep, UnitId(prep, 0), 1);

            TeamSetup team = prep.BuildTeam((id, form) => Definitions()[id]);

            Assert.That(team.Placements.Count, Is.EqualTo(0));
        }

        [Test]
        public void AMissingDefinitionFunctionIsRefused()
        {
            Assert.Throws<ArgumentNullException>(() => NewPrep().BuildTeam(null));
        }

        [Test]
        public void TheBattleEngineAcceptsTheTeamAndTheStrongerSideWins()
        {
            PrepState prep = NewPrep();
            RecruitUnits(prep, UnitId(prep, 0), 1);
            MoveOk(prep, Bench(0), Board(3, 2));
            var strong = new UnitDefinition("strong", 500, 50);
            var weak = new UnitDefinition("weak", 10, 1);
            TeamSetup teamA = prep.BuildTeam((id, form) => strong);
            var teamB = new TeamSetup(new[] { new UnitPlacement(weak, 1, new Cell(3, 3)) });

            BattleResult result = BattleEngine.Simulate(1, teamA, teamB);

            Assert.That(result.Winner, Is.EqualTo(BattleWinner.TeamA));
        }
    }
}
