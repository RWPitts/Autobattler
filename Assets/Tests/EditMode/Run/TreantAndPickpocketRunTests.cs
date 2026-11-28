using System.Collections.Generic;
using Autobattler.Simulation;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestPlay;

namespace Autobattler.Run.Tests
{
    /// <summary>
    /// What the run does with the last roster pieces: Pickpocket gold is paid with the fight's income (the player's Cutpurses only, and not after an
    /// unbeaten boss), and a treant, which is battle-only, never becomes a fallen unit, a slot or a unit of the run.
    /// </summary>
    public class TreantAndPickpocketRunTests
    {
        private static UnitDefinition Cutpurse()
        {
            return new UnitDefinition("Cutpurse", 100000, 100, critEvery: 0, passive: UnitPassive.Pickpocket);
        }

        private static UnitDefinition Victim()
        {
            return new UnitDefinition("Victim", 50, 1, attackRange: 6, attackInterval: 100000, critEvery: 0);
        }

        private static BattleResult Kills(UnitDefinition thief, Team thiefTeam, int victims)
        {
            var thiefPlacement = new UnitPlacement(thief, 1, new Cell(3, thiefTeam == Team.TeamA ? 2 : 3));
            var victimPlacements = new List<UnitPlacement>();
            int[] columns = { 3, 2, 4 };
            for (int i = 0; i < victims; i++)
            {
                victimPlacements.Add(new UnitPlacement(Victim(), 1, new Cell(columns[i], thiefTeam == Team.TeamA ? 3 : 2)));
            }

            var thiefTeamSetup = new TeamSetup(new[] { thiefPlacement });
            var victimTeamSetup = new TeamSetup(victimPlacements);
            return thiefTeam == Team.TeamA ? BattleEngine.Simulate(1, thiefTeamSetup, victimTeamSetup) : BattleEngine.Simulate(1, victimTeamSetup, thiefTeamSetup);
        }

        [Test]
        public void OnlyThePlayersCutpurseStealsForThePlayer()
        {
            Assert.That(FightPickpocket.GoldOf(Kills(Cutpurse(), Team.TeamA, 3)), Is.EqualTo(3));
            Assert.That(FightPickpocket.GoldOf(Kills(Cutpurse(), Team.TeamB, 3)), Is.EqualTo(0), "an enemy Cutpurse earns nothing and takes nothing");
            Assert.That(FightPickpocket.GoldOf(Kills(Cutpurse(), Team.TeamB, 3)), Is.EqualTo(0));
        }

        [Test]
        public void AFightWithoutACutpurseStealsNothing()
        {
            var plain = new UnitDefinition("Plain", 100000, 100, critEvery: 0);

            Assert.That(FightPickpocket.GoldOf(Kills(plain, Team.TeamA, 2)), Is.EqualTo(0));
        }

        [TestCase(FightOutcome.Win, 7 + 3)]
        [TestCase(FightOutcome.Draw, 5 + 3)]
        [TestCase(FightOutcome.Loss, 5 + 3)]
        public void StolenGoldIsPaidWithTheIncomeAfterAWinADrawOrALoss(FightOutcome outcome, int paid)
        {
            RunState run = NewRun();
            run.MoveTo(run.Choices[0]);
            int before = run.Prep.Gold;

            Assert.That(run.ResolveFight(outcome, null, 3), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Gold, Is.EqualTo(before + paid));
        }

        [Test]
        public void TheBossPaysNoStolenGoldForALossOrADrawButPaysItForAWin()
        {
            foreach (FightOutcome outcome in new[] { FightOutcome.Loss, FightOutcome.Draw })
            {
                RunState run = NewRun();
                GoToBoss(run);
                int before = run.Prep.Gold;

                run.ResolveFight(outcome, null, 4);

                Assert.That(run.Prep.Gold, Is.EqualTo(before), outcome + " at the boss pays nothing, stolen gold included");
            }

            RunState won = NewRun();
            GoToBoss(won);
            int goldBefore = won.Prep.Gold;

            won.ResolveFight(FightOutcome.Win, null, 4);

            Assert.That(won.Prep.Gold, Is.EqualTo(goldBefore + RunRules.FightGold(RunRules.BOSS_FLOOR, FightOutcome.Win, true) + 4));
        }

        [TestCase(0, FightOutcome.Win, false, 0)]
        [TestCase(5, FightOutcome.Win, false, 5)]
        [TestCase(5, FightOutcome.Loss, false, 5)]
        [TestCase(5, FightOutcome.Draw, false, 5)]
        [TestCase(5, FightOutcome.Win, true, 5)]
        [TestCase(5, FightOutcome.Loss, true, 0)]
        [TestCase(5, FightOutcome.Draw, true, 0)]
        public void ThePickpocketPayFollowsTheBossNoGoldRule(int stolen, FightOutcome outcome, bool isBoss, int expected)
        {
            Assert.That(RunRules.PickpocketPay(stolen, outcome, isBoss), Is.EqualTo(expected));
        }

        [Test]
        public void ATreantThatFallsIsNeverAFallenUnitOrABoardSlot()
        {
            RunState run = NewRun();
            run.MoveTo(run.Choices[0]);
            PlaceUnit(run, BoardSlot(3, 0), 1, "Keeper");
            var treant = new UnitDefinition("Treant", 40, 1, critEvery: 0);
            var keeper = new UnitDefinition("Keeper", 100000, 1, attackRange: 6, critEvery: 0, maxMana: 10, ability: new AbilityDefinition("Summon", AbilityTargeting.Self, AbilityEffect.Summon(treant)));
            TeamSetup teamA = run.Prep.BuildTeam((id, form) => keeper);
            var teamB = new TeamSetup(new[] { new UnitPlacement(new UnitDefinition("Shooter", 100000, 30, attackRange: 6, critEvery: 0, passive: UnitPassive.Deadeye), 1, new Cell(3, 5)) });

            BattleResult result = BattleEngine.Simulate(3, teamA, teamB);
            List<Slot> fallen = FightFallen.SlotsOf(run.Prep.Roster, result);

            bool treantFell = false;
            foreach (UnitFinalState unit in result.Units)
            {
                treantFell |= unit.IsSummoned && !unit.IsAlive;
            }

            Assert.That(treantFell, Is.True, "a treant grew and fell in this fight");
            Assert.That(result.Units.Count, Is.GreaterThan(2));
            Assert.That(fallen, Is.Empty, "the Keeper survived, and the treants are not units of the run");
        }

        [Test]
        public void AFightThatEndsWithOnlyATreantAliveCountsAsNoUnitOfTheRunFallingBeyondTheBoardUnits()
        {
            RunState run = NewRun();
            run.MoveTo(run.Choices[0]);
            PlaceUnit(run, BoardSlot(3, 0), 1, "Keeper");
            var treant = new UnitDefinition("Treant", 100000, 1, critEvery: 0);
            var keeper = new UnitDefinition("Keeper", 50, 1, attackRange: 6, critEvery: 0, maxMana: 10, ability: new AbilityDefinition("Summon", AbilityTargeting.Self, AbilityEffect.Summon(treant)));
            TeamSetup teamA = run.Prep.BuildTeam((id, form) => keeper);
            var teamB = new TeamSetup(new[] { new UnitPlacement(new UnitDefinition("Shooter", 100000, 30, attackRange: 6, critEvery: 0), 1, new Cell(3, 5)) });

            BattleResult result = BattleEngine.Simulate(3, teamA, teamB);
            List<Slot> fallen = FightFallen.SlotsOf(run.Prep.Roster, result);

            Assert.That(result.Winner, Is.EqualTo(BattleWinner.Draw), "the treant keeps the team alive to the time limit");
            Assert.That(fallen, Is.EqualTo(new[] { BoardSlot(3, 0) }), "only the Keeper, a unit of the run, fell");
        }
    }
}
