using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.RosterUnits;
using static Autobattler.Simulation.Tests.ShapeUnits;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// Summon Treant: at full mana the Grove Keeper grows a treant in the empty cell directly in front of it (or the nearest empty cell of its side), a
    /// battle-only unit that counts for ending the fight, scales with the Keeper's rank, and is credited to the Keeper in the recap.
    /// </summary>
    public class SummonTests
    {
        private const int KEEPER = 0;

        private static List<BattleEvent> Summons(BattleResult result)
        {
            return EventsOf(result, BattleEventType.Summoned);
        }

        /// <summary>Team A's Keeper at (3, 0) with a statue to shoot at in the enemy half; the other units are as given.</summary>
        private static BattleResult KeeperFight(UnitPlacement keeper, params UnitPlacement[] others)
        {
            return Fight(TeamOf(new[] { keeper }.Concat(others).ToArray()), TeamOf(Place(Statue(), 3, 5)));
        }

        [Test]
        public void TheKeeperGrowsATreantInTheCellInFrontOfItWhenItCasts()
        {
            BattleResult result = KeeperFight(Place(Keeper(Treant()), 3, 0));

            BattleEvent cast = EventsOf(result, BattleEventType.Cast, KEEPER).First();
            BattleEvent summoned = Summons(result).First();

            Assert.That(cast.Tick, Is.EqualTo(KEEPER_FIRST_CAST_TICK));
            Assert.That(cast.OtherUnitId, Is.EqualTo(KEEPER), "it casts on itself");
            Assert.That(summoned.Tick, Is.EqualTo(cast.Tick));
            Assert.That(summoned.To, Is.EqualTo(new Cell(3, 1)));
            Assert.That(summoned.OtherUnitId, Is.EqualTo(KEEPER));
            Assert.That(summoned.UnitId, Is.EqualTo(2), "after the two placed units");
            Assert.That(summoned.Amount, Is.EqualTo(TREANT_HP));
        }

        [Test]
        public void TheTreantIsAUnitOfTheKeepersTeamThatFights()
        {
            BattleResult result = KeeperFight(Place(Keeper(Treant()), 3, 0));

            UnitFinalState treant = result.Units[2];

            Assert.That(treant.Team, Is.EqualTo(Team.TeamA));
            Assert.That(treant.IsSummoned, Is.True);
            Assert.That(treant.SummonerId, Is.EqualTo(KEEPER));
            Assert.That(treant.Definition.Name, Is.EqualTo("Treant"));
            Assert.That(EventsOf(result, BattleEventType.Attacked, 2), Is.Not.Empty);
            Assert.That(result.Units[KEEPER].IsSummoned, Is.False);
        }

        [Test]
        public void TheTreantsHpAndDamageScaleWithTheKeepersRank()
        {
            BattleResult result = KeeperFight(Place(Keeper(Treant()), 3, 0, rank: 3));

            UnitFinalState treant = result.Units[2];

            Assert.That(treant.Rank, Is.EqualTo(3));
            Assert.That(treant.MaxHp, Is.EqualTo(SimulationRules.ScaleByRank(TREANT_HP, 3)));
            Assert.That(Summons(result).First().Amount, Is.EqualTo(SimulationRules.ScaleByRank(TREANT_HP, 3)));
        }

        [Test]
        public void ATakenCellInFrontMeansTheNearestEmptyCellOnTheSameSideNearestTheEnemy()
        {
            BattleResult result = KeeperFight(Place(Keeper(Treant()), 3, 0), Place(Statue(), 3, 1));

            Assert.That(Summons(result).First().To, Is.EqualTo(new Cell(2, 2)), "of the cells beside (3, 1), the ones nearest the enemy, then the lowest column");
        }

        [Test]
        public void AKeeperInTheFrontRowGrowsItsTreantBesideItBecauseTheCellInFrontIsTheEnemysHalf()
        {
            BattleResult result = KeeperFight(Place(Keeper(Treant()), 3, 2));

            Assert.That(Summons(result).First().To, Is.EqualTo(new Cell(2, 2)));
        }

        [Test]
        public void ATeamBKeeperGrowsItsTreantTowardTheOtherEnd()
        {
            BattleResult result = Fight(TeamOf(Place(Statue(), 3, 0)), TeamOf(Place(Keeper(Treant()), 3, 5)));

            Assert.That(Summons(result).First().To, Is.EqualTo(new Cell(3, 4)));
            Assert.That(result.Units[Summons(result).First().UnitId].Team, Is.EqualTo(Team.TeamB));
        }

        [Test]
        public void AKeeperWithNoEmptyCellOnItsSideSpendsTheManaAndGrowsNothing()
        {
            var placements = new List<UnitPlacement> { Place(Keeper(Treant()), 3, 0) };
            for (int row = 0; row < SimulationRules.ROWS_PER_TEAM; row++)
            {
                for (int column = 0; column < SimulationRules.COLUMNS; column++)
                {
                    if (!(row == 0 && column == 3))
                    {
                        placements.Add(Place(Statue(), column, row));
                    }
                }
            }

            BattleResult result = Fight(TeamOf(placements.ToArray()), TeamOf(Place(Statue(), 3, 5)));

            Assert.That(EventsOf(result, BattleEventType.Cast, KEEPER), Is.Not.Empty, "it still casts");
            Assert.That(Summons(result), Is.Empty);
            Assert.That(result.Units.Count, Is.EqualTo(placements.Count + 1));
        }

        [Test]
        public void EveryCastGrowsANewTreantWithItsOwnId()
        {
            BattleResult result = KeeperFight(Place(Keeper(Treant(maxHp: TestUnits.BIG_HP)), 3, 0));

            List<BattleEvent> summons = Summons(result).Take(3).ToList();

            Assert.That(summons.Count, Is.EqualTo(3));
            Assert.That(summons.Select(e => e.UnitId), Is.EqualTo(new[] { 2, 3, 4 }));
            Assert.That(summons.Select(e => e.Tick), Is.EqualTo(new[] { KEEPER_FIRST_CAST_TICK, KEEPER_FIRST_CAST_TICK + 40, KEEPER_FIRST_CAST_TICK + 80 }));
        }

        [Test]
        public void ATeamWithALivingTreantHasNotLost()
        {
            // The Keeper dies at tick 30, the tick it casts; its treant (which the hitter can't hurt) keeps the team in the fight until sudden death.
            UnitDefinition keeper = Keeper(Treant(maxHp: TestUnits.BIG_HP), maxHp: 50);
            BattleResult result = Fight(TeamOf(Place(keeper, 3, 0)), TeamOf(Place(Hitter(30), 3, 5)));

            Assert.That(EventsOf(result, BattleEventType.Died, KEEPER).Count, Is.EqualTo(1));
            Assert.That(Summons(result).Count, Is.EqualTo(1));
            Assert.That(result.Winner, Is.Not.EqualTo(BattleWinner.TeamB));
            Assert.That(result.EndTick, Is.GreaterThan(SimulationRules.SUDDEN_DEATH_START_TICKS));
        }

        [Test]
        public void ATeamLosesOnceItsLastTreantFalls()
        {
            // Fragile treant, fragile Keeper: both fall to the enemy, which then wins.
            UnitDefinition keeper = Keeper(Treant(maxHp: 40), maxHp: 50);
            BattleResult result = Fight(TeamOf(Place(keeper, 3, 0)), TeamOf(Place(Hitter(30), 3, 5)));

            Assert.That(Summons(result).Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(result.Winner, Is.EqualTo(BattleWinner.TeamB));
            int lastDeath = EventsOf(result, BattleEventType.Died).Max(e => e.Tick);
            Assert.That(result.EndTick, Is.EqualTo(lastDeath));
        }

        [Test]
        public void TheRecapCreditsTheTreantsDamageAndDamageTakenToTheKeeperAndListsNoTreant()
        {
            BattleResult result = KeeperFight(Place(Keeper(Treant()), 3, 0));

            FightRecap recap = FightRecap.Build(result);
            UnitRecap keeper = recap.TeamA.Single();
            int treantDealt = result.Events.Where(e => e.Type == BattleEventType.Damaged && result.Units[e.OtherUnitId].IsSummoned).Sum(e => e.Amount);
            int keeperDealt = result.Events.Where(e => e.Type == BattleEventType.Damaged && e.OtherUnitId == KEEPER).Sum(e => e.Amount);

            Assert.That(treantDealt, Is.GreaterThan(0));
            Assert.That(recap.TeamA.Count, Is.EqualTo(1), "the treant has no row of its own");
            Assert.That(recap.TeamB.Count, Is.EqualTo(1));
            Assert.That(keeper.DamageDealt, Is.EqualTo(keeperDealt + treantDealt));
        }

        [Test]
        public void ATreantsDamageTakenCountsForTheKeeper()
        {
            // A Deadeye shoots the weakest unit in range, which is the treant (the Keeper has far more HP).
            BattleResult result = Fight(TeamOf(Place(Keeper(Treant(), maxHp: TestUnits.BIG_HP), 3, 0)), TeamOf(Place(Sniper(10), 3, 5)));

            FightRecap recap = FightRecap.Build(result);
            int treantTaken = result.Events.Where(e => e.Type == BattleEventType.Damaged && e.UnitId == 2).Sum(e => e.Amount);
            int taken = result.Events.Where(e => e.Type == BattleEventType.Damaged && result.Units[e.UnitId].Team == Team.TeamA).Sum(e => e.Amount);

            Assert.That(treantTaken, Is.GreaterThan(0));
            Assert.That(recap.TeamA.Single().DamageTaken, Is.EqualTo(taken));
        }

        [Test]
        public void MirroredKeepersGrowMirroredTreants()
        {
            TeamSetup teamA = TeamOf(Place(Keeper(Treant(), 600), 3, 0), Place(Keeper(Treant(), 600), 5, 1), Place(Statue(maxHp: 600), 3, 2));
            BattleResult result = Fight(teamA, Mirror(teamA), 5);

            Assert.That(Summons(result).Count, Is.GreaterThanOrEqualTo(4));
            Assert.That(result.Winner, Is.EqualTo(BattleWinner.Draw));
            CollectionAssert.AreEqual(
                result.Events.Select(e => Describe(e, e.UnitId, e.OtherUnitId, e.From, e.To)).OrderBy(s => s, System.StringComparer.Ordinal).ToList(),
                result.Events.Select(e => DescribeMirrored(result, e, 3)).OrderBy(s => s, System.StringComparer.Ordinal).ToList());
        }

        [Test]
        public void TwoKeepersOfOneTeamCastingTogetherGrowTreantsOnDifferentCells()
        {
            BattleResult result = Fight(TeamOf(Place(Keeper(Treant()), 3, 0), Place(Keeper(Treant()), 3, 1)), TeamOf(Place(Statue(), 3, 5)));

            List<BattleEvent> firstCasts = Summons(result).Where(e => e.Tick == KEEPER_FIRST_CAST_TICK).ToList();

            Assert.That(firstCasts.Count, Is.EqualTo(2));
            Assert.That(firstCasts[0].To, Is.Not.EqualTo(firstCasts[1].To));
        }

        [Test]
        public void ASummonFightReplaysIdentically()
        {
            TeamSetup teamA = TeamOf(Place(Keeper(Treant(), 600), 3, 0), Place(Statue(maxHp: 300), 2, 1));
            TeamSetup teamB = TeamOf(Place(Hitter(15), 3, 5), Place(Keeper(Treant(), 600), 2, 4));

            Assert.That(EventHash.Compute(Fight(teamA, teamB, 3).Events), Is.EqualTo(EventHash.Compute(Fight(teamA, teamB, 3).Events)));
        }

        [Test]
        public void ASummonNeedsSelfTargetingAndSelfTargetingNeedsASummon()
        {
            Assert.Throws<System.ArgumentException>(() => new AbilityDefinition("Bad", AbilityTargeting.CurrentTarget, AbilityEffect.Summon(Treant())));
            Assert.Throws<System.ArgumentException>(() => new AbilityDefinition("Bad", AbilityTargeting.Self, AbilityEffect.Damage(DamageType.Physical, 10)));
            Assert.Throws<System.ArgumentNullException>(() => AbilityEffect.Summon(null));
        }
    }
}
