using System.Collections.Generic;
using System.Linq;
using Autobattler.Simulation;
using NUnit.Framework;
using static Autobattler.Tests.CapstoneFights;

namespace Autobattler.Tests
{
    /// <summary>
    /// The capstone tells (step 5j.3 F1): each time a capstone does something the fight tells it with a CapstoneFired event, from the
    /// capstone's unit, on the unit it acted on, right before the events it explains.
    /// </summary>
    public class CapstoneFiredTests
    {
        private static readonly AbilityDefinition BOLT = new AbilityDefinition("Bolt", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 1));

        private static List<int> FiredAt(IReadOnlyList<BattleEvent> events, ClassCapstone capstone)
        {
            var found = new List<int>();
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Type == BattleEventType.CapstoneFired && events[i].Capstone == capstone)
                {
                    found.Add(i);
                }
            }

            return found;
        }

        /// <summary>The one CapstoneFired of the capstone, from <paramref name="unitId"/> on <paramref name="otherUnitId"/>, with the event right after it of <paramref name="next"/>'s type on the same tick.</summary>
        private static BattleEvent AssertFiredOnceBefore(IReadOnlyList<BattleEvent> events, ClassCapstone capstone, int unitId, int otherUnitId, BattleEventType next)
        {
            int at = FiredAt(events, capstone).Single();
            BattleEvent fired = events[at];
            Assert.AreEqual(unitId, fired.UnitId, "the capstone's unit");
            Assert.AreEqual(otherUnitId, fired.OtherUnitId, "the unit it acted on");
            Assert.AreEqual(next, events[at + 1].Type, "right before the event it explains");
            Assert.AreEqual(fired.Tick, events[at + 1].Tick);
            return events[at + 1];
        }

        private static void AssertFired(BattleEvent fired, int unitId, int otherUnitId)
        {
            Assert.AreEqual(unitId, fired.UnitId, "the capstone's unit");
            Assert.AreEqual(otherUnitId, fired.OtherUnitId, "the unit it acted on");
        }

        [Test]
        public void LastStandFiresAsItTakesTheBlow()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Paladin", 50, 1), 3, 1, ClassCapstone.LastStand), Place(Unit("Ally", 10, 1), 3, 2) },
                new[] { Place(Unit("Brute", SOLID, 100), 3, 3) });

            BattleEvent blow = AssertFiredOnceBefore(result.Events, ClassCapstone.LastStand, 0, 1, BattleEventType.Damaged);
            Assert.AreEqual(0, blow.UnitId, "the Paladin's damage");
        }

        [Test]
        public void ChallengeFiresOncePerPulseThatTauntsAnEnemy()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Paladin", SOLID, 1), 1, 1, ClassCapstone.Challenge), Place(Unit("Ally", SOLID, 1), 3, 2) },
                new[] { Place(Unit("Near", SOLID, 1, range: 6), 3, 3), Place(Unit("Near too", SOLID, 1, range: 6), 2, 3) });

            List<int> fired = FiredAt(result.Events, ClassCapstone.Challenge);
            int taunts = result.Events.Count(e => e.Type == BattleEventType.StatusApplied && e.Status == StatusKind.Taunt && e.Tick == 0);

            Assert.AreEqual(2, taunts);
            Assert.AreEqual(1, fired.Count, "one tell for the pulse, however many it taunts");
            AssertFired(result.Events[fired[0]], 0, BattleEvent.NO_UNIT);
            Assert.AreEqual(StatusKind.Taunt, result.Events[fired[0] + 1].Status);
        }

        [Test]
        public void ChallengeWithNoEnemyInRangeDoesNotFire()
        {
            BattleState state = State(
                new[] { Place(Unit("Paladin", SOLID, 1), 3, 0, ClassCapstone.Challenge) },
                new[] { Place(Unit("Far", SOLID, 1), 3, 5) });

            Challenge.CheckFightStart(state);

            Assert.That(Of(state, BattleEventType.CapstoneFired), Is.Empty);
        }

        [Test]
        public void HallowedGroundFiresWhenItsAuraBlocksAStatusButNotForAUnitImmuneOnItsOwn()
        {
            BattleState state = State(
                new[]
                {
                    Place(Unit("Cleric", 100, 1), 3, 0, ClassCapstone.HallowedGround),
                    Place(Unit("Plain", 100, 1), 2, 0),
                    Place(Unit("Stand Fast", 100, 1, passive: UnitPassive.StandFast), 3, 1),
                },
                new[] { Place(Unit("Enemy", 100, 1), 3, 5) });
            BattleUnit enemy = state.Units[3];

            Assert.IsFalse(Immunities.TryApplyNow(state, enemy, state.Units[2], StatusKind.Stun, 10));
            Assert.That(Of(state, BattleEventType.CapstoneFired), Is.Empty, "the Stand Fast blocks it on its own");

            Assert.IsFalse(Immunities.TryApplyNow(state, enemy, state.Units[1], StatusKind.Root, 10));
            AssertFired(Of(state, BattleEventType.CapstoneFired).Single(), 0, 1);
            Assert.AreEqual(ClassCapstone.HallowedGround, Of(state, BattleEventType.CapstoneFired).Single().Capstone);
        }

        [Test]
        public void MartyrdomFiresBeforeItsHeals()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Cleric", 600, 1), 3, 2, ClassCapstone.Martyrdom), Place(Unit("Hurt", 1000, 1, range: 6), 3, 0).StartingAtHalfHp() },
                new[] { Place(Unit("Brute", SOLID, 1000), 3, 3) });

            BattleEvent heal = AssertFiredOnceBefore(result.Events, ClassCapstone.Martyrdom, 0, BattleEvent.NO_UNIT, BattleEventType.Healed);
            Assert.AreEqual(1, heal.UnitId);
        }

        [Test]
        public void WildGrowthFiresBeforeEachTreant()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Druid", SOLID, 1, range: 6), 3, 0, ClassCapstone.WildGrowth, Unit("Treant", SOLID, 1)) },
                new[] { Place(Unit("Wall", SOLID, 1), 3, 5) });

            List<int> fired = FiredAt(result.Events, ClassCapstone.WildGrowth);
            int grown = result.Events.Count(e => e.Type == BattleEventType.Summoned && e.OtherUnitId == 0);

            Assert.AreEqual(grown, fired.Count);
            Assert.That(fired, Has.All.Matches<int>(i => result.Events[i + 1].Type == BattleEventType.Summoned && result.Events[i].UnitId == 0));
        }

        [Test]
        public void RegrowthFiresBeforeTheDruidGrowsBack()
        {
            BattleState state = State(
                new[] { Place(Unit("Druid", 100, 1, classId: ClassIds.DRUID), 3, 2, ClassCapstone.Regrowth) },
                new[] { Place(Unit("Enemy", 100, 1), 3, 5) });
            BattleUnit druid = state.Units[0];
            druid.Hp = 0;
            druid.MarkDead();
            state.Grid.Remove(druid);
            DruidThornbush.OnFallen(state, druid);

            state.Tick = SimulationRules.REGROWTH_TICKS;
            Regrowth.Check(state);

            AssertFiredOnceBefore(state.Events, ClassCapstone.Regrowth, 0, 2, BattleEventType.Regrew);
        }

        [Test]
        public void TwinCastFiresWhenTheSecondFiringIsReadied()
        {
            var bolt = new AbilityDefinition("Bolt", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 100));
            BattleResult result = Fight(
                new[] { Place(Unit("Wizard", SOLID, 1, range: 6, ability: bolt, maxMana: SimulationRules.MANA_PER_ATTACK), 3, 0, ClassCapstone.TwinCast) },
                new[] { Place(Unit("Wall", SOLID, 1, range: 6), 3, 5) });

            int firstCast = Of(result, BattleEventType.Cast, 0).First().Tick;
            int fired = FiredAt(result.Events, ClassCapstone.TwinCast).First();

            Assert.AreEqual(firstCast, result.Events[fired].Tick);
            AssertFired(result.Events[fired], 0, BattleEvent.NO_UNIT);
            Assert.AreEqual(BattleEventType.ManaChanged, result.Events[fired + 1].Type, "the refilled mana");
            int casts = Of(result, BattleEventType.Cast, 0).Count();
            Assert.AreEqual((casts + 1) / 2, FiredAt(result.Events, ClassCapstone.TwinCast).Count, "once per first firing, not on the second");
        }

        [Test]
        public void TwinCastOnARimeBurstFiresWhenItsSecondBurstIsSet()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Frostcaller", SOLID, 1, passive: UnitPassive.RimBurst), 3, 2, ClassCapstone.TwinCast) },
                new[] { Place(Unit("Brute", SOLID, 1), 3, 3) });

            int firstFreeze = Of(result, BattleEventType.StatusApplied, 1).First(e => e.Status == StatusKind.Freeze).Tick;
            BattleEvent fired = result.Events[FiredAt(result.Events, ClassCapstone.TwinCast).Single()];

            AssertFired(fired, 0, BattleEvent.NO_UNIT);
            Assert.AreEqual(firstFreeze, fired.Tick);
        }

        [Test]
        public void BlinkFiresBeforeATeleportAndOnlyBlinksAreTeleports()
        {
            BattleResult blink = Fight(
                new[] { Place(Unit("Wizard", SOLID, 1, range: 6), 3, 2, ClassCapstone.Blink) },
                new[] { Place(Unit("Diver", SOLID, 1), 3, 3) });

            List<int> fired = FiredAt(blink.Events, ClassCapstone.Blink);
            List<BattleEvent> moves = Of(blink, BattleEventType.Moved, 0).ToList();

            Assert.AreEqual(moves.Count, fired.Count);
            Assert.That(fired, Has.All.Matches<int>(i => blink.Events[i + 1].Type == BattleEventType.Moved && blink.Events[i + 1].IsTeleport));
            Assert.That(blink.Events.Where(e => e.Type == BattleEventType.Moved && e.UnitId != 0), Has.None.Matches<BattleEvent>(e => e.IsTeleport),
                "a walk is no teleport");

            BattleResult leap = ShadowStepFight();
            Assert.That(Of(leap, BattleEventType.Moved, 0), Has.None.Matches<BattleEvent>(e => e.IsTeleport), "nor is a leap");
        }

        [Test]
        public void EagleEyeFiresOnAnAttackPastItsNormalRange()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Sharpshooter", SOLID, 1, range: 3), 0, 0, ClassCapstone.EagleEye) },
                new[] { Place(Unit("Far shooter", SOLID, 1, range: 6), 6, 5) });

            List<int> fired = FiredAt(result.Events, ClassCapstone.EagleEye);

            Assert.AreEqual(Of(result, BattleEventType.Attacked, 0).Count(), fired.Count, "every shot is past range 3");
            AssertFired(result.Events[fired[0]], 0, 1);
            Assert.AreEqual(BattleEventType.Attacked, result.Events[fired[0] + 1].Type);
        }

        [Test]
        public void EagleEyeWithinItsNormalRangeDoesNotFire()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Sharpshooter", SOLID, 1, range: 3), 3, 2, ClassCapstone.EagleEye) },
                new[] { Place(Unit("Close", SOLID, 1, range: 6), 3, 4) });

            Assert.That(Of(result, BattleEventType.Attacked, 0), Is.Not.Empty);
            Assert.That(FiredAt(result.Events, ClassCapstone.EagleEye), Is.Empty);
        }

        [Test]
        public void SnaresFiresOncePerRangerBeforeItsTraps()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Ranger", SOLID, 1, range: 6), 2, 0, ClassCapstone.Snares), Place(Unit("Ranger 2", SOLID, 1, range: 6), 3, 0, ClassCapstone.Snares) },
                new[] { Place(Unit("Enemy", SOLID, 1), 3, 5) });

            List<int> fired = FiredAt(result.Events, ClassCapstone.Snares);

            Assert.That(fired.Select(i => result.Events[i].UnitId), Is.EqualTo(new[] { 0, 1 }));
            Assert.That(fired, Has.All.Matches<int>(i => result.Events[i + 1].Type == BattleEventType.TrapSet && result.Events[i + 1].UnitId == result.Events[i].UnitId));
        }

        [Test]
        public void DominateFiresBeforeItTakesItsTarget()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Warlock", SOLID, 1, range: 6, ability: BOLT, maxMana: 40, classId: ClassIds.WARLOCK), 3, 0, ClassCapstone.Dominate) },
                new[] { Place(Unit("Thrall", SOLID, 1, range: 6), 3, 4), Place(Unit("Mate", SOLID, 1, range: 6), 6, 5) });

            int first = FiredAt(result.Events, ClassCapstone.Dominate).First();

            AssertFired(result.Events[first], 0, 1);
            Assert.AreEqual(BattleEventType.Dominated, result.Events[first + 1].Type);
            Assert.AreEqual(result.Events.Count(e => e.Type == BattleEventType.Dominated), FiredAt(result.Events, ClassCapstone.Dominate).Count, "a refresh too");
        }

        [Test]
        public void CurseLinkFiresOncePerShareBeforeTheSharedDamage()
        {
            BattleState state = State(
                new[] { Place(Unit("Hitter", 100, 1), 0, 0), Place(Unit("Warlock", 100, 1), 2, 0, ClassCapstone.CurseLink) },
                new[] { Place(Unit("Victim", 1000, 1), 0, 5), Place(Unit("Cursed", 1000, 1), 2, 5), Place(Unit("Cursed too", 1000, 1), 4, 5) });
            for (int i = 2; i < 5; i++)
            {
                state.Units[i].Status.Apply(StatusKind.Curse, 0, 100);
            }

            state.Tick = 1;
            var pending = new PendingEffects(state);
            pending.AddDamage(state.Units[0], state.Units[2], 100, DamageType.Magic, false);
            pending.ApplyAll();

            int fired = FiredAt(state.Events, ClassCapstone.CurseLink).Single();
            int firstShare = state.Events.FindIndex(e => e.Type == BattleEventType.Damaged && e.IsShared);

            AssertFired(state.Events[fired], 1, 2);
            Assert.That(fired, Is.LessThan(firstShare), "before the shared damage");
            Assert.AreEqual(2, state.Events.Count(e => e.Type == BattleEventType.Damaged && e.IsShared), "one tell for two receivers");
        }

        [Test]
        public void BloodlustFiresForEachStackWithTheFallenEnemy()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Barbarian", SOLID, 100), 3, 2, ClassCapstone.Bloodlust) },
                new[] { Place(Unit("Weak", 50, 1), 3, 3), Place(Unit("Weak", 50, 1), 2, 3), Place(Unit("Wall", SOLID, 1, range: 6), 3, 5) });

            List<BattleEvent> fired = FiredAt(result.Events, ClassCapstone.Bloodlust).Select(i => result.Events[i]).ToList();

            Assert.That(fired.Select(e => e.OtherUnitId), Is.EquivalentTo(new[] { 1, 2 }));
            Assert.That(fired, Has.All.Matches<BattleEvent>(e => e.UnitId == 0));
            Assert.AreEqual(Of(result, BattleEventType.Died, 1).Single().Tick, fired.Single(e => e.OtherUnitId == 1).Tick);
        }

        [Test]
        public void RampageFiresOncePerSwingThatHitsAnotherEnemy()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Barbarian", SOLID, 10), 3, 2, ClassCapstone.Rampage) },
                new[] { Place(Unit("Left", SOLID, 1), 2, 3), Place(Unit("Middle", SOLID, 1), 3, 3), Place(Unit("Right", SOLID, 1), 4, 3) });

            BattleEvent swing = Of(result, BattleEventType.Attacked, 0).First();
            List<int> fired = FiredAt(result.Events, ClassCapstone.Rampage).Where(i => result.Events[i].Tick == swing.Tick).ToList();

            Assert.AreEqual(1, fired.Count);
            AssertFired(result.Events[fired[0]], 0, swing.OtherUnitId);
            Assert.AreEqual(BattleEventType.Attacked, result.Events[fired[0] - 1].Type, "after the attack, before its damage");
        }

        [Test]
        public void RampageWithNoOtherEnemyNextToItDoesNotFire()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Barbarian", SOLID, 10), 3, 2, ClassCapstone.Rampage) },
                new[] { Place(Unit("Alone", SOLID, 1), 3, 3) });

            Assert.That(FiredAt(result.Events, ClassCapstone.Rampage), Is.Empty);
        }

        private static BattleResult ShadowStepFight()
        {
            return Fight(
                new[] { Place(Unit("Rogue", SOLID, 1000, classId: ClassIds.ROGUE), 3, 2, ClassCapstone.ShadowStep), Place(Unit("Rogue friend", SOLID, 1, classId: ClassIds.ROGUE), 0, 0) },
                new[] { Place(Unit("Weak", 10, 1), 3, 3), Place(Unit("Prey", 2000, 1, range: 6), 2, 4), Place(Unit("Tough", 5000, 1, range: 6), 5, 4) });
        }

        [Test]
        public void ShadowStepFiresBeforeItsLeap()
        {
            BattleResult result = ShadowStepFight();

            int fired = FiredAt(result.Events, ClassCapstone.ShadowStep).First();

            AssertFired(result.Events[fired], 0, 3);
            Assert.AreEqual(BattleEventType.Moved, result.Events[fired + 1].Type);
            Assert.AreEqual(0, result.Events[fired + 1].UnitId);
        }

        [TestCase("shield", true)]
        [TestCase("guard", true)]
        [TestCase("save", true)]
        [TestCase("nothing", false)]
        public void AssassinsEdgeFiresOnlyWhenItsHitSkipsSomething(string skipped, bool fires)
        {
            BattleState state = State(
                new[]
                {
                    Place(Unit("Victim", 100, 1), 3, 0),
                    Place(Unit("Helper", 100, 1, passive: skipped == "guard" ? UnitPassive.Guard : skipped == "save" ? UnitPassive.DeathWard : UnitPassive.None), 3, 1),
                },
                new[] { Place(Unit("Rogue", 100, 1, range: 6), 3, 5, ClassCapstone.AssassinsEdge) });
            BattleUnit victim = state.Units[0];
            if (skipped == "shield")
            {
                victim.AddShield(50, 0, victim);
            }

            var pending = new PendingEffects(state);
            pending.AddDamage(state.Units[2], victim, skipped == "save" ? 500 : 30, DamageType.Physical, false, isBasicAttack: true);
            pending.ApplyAll();

            List<int> fired = FiredAt(state.Events, ClassCapstone.AssassinsEdge);
            Assert.AreEqual(fires ? 1 : 0, fired.Count);
            if (fires)
            {
                AssertFired(state.Events[fired[0]], 2, 0);
                Assert.AreEqual(BattleEventType.Damaged, state.Events[fired[0] + 1].Type);
                Assert.AreEqual(0, state.Events[fired[0] + 1].UnitId, "before the victim's damage");
            }
        }

        [Test]
        public void AFightWithNoCapstonesHasNoCapstoneFired()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Fighter", 500, 20), 3, 1), Place(Unit("Archer", 300, 15, range: 6), 2, 0) },
                new[] { Place(Unit("Brute", 600, 25), 3, 4), Place(Unit("Caster", 300, 10, range: 6, ability: BOLT, maxMana: 40), 4, 5) });

            Assert.That(result.Events.Where(e => e.Type == BattleEventType.CapstoneFired), Is.Empty);
        }
    }
}
