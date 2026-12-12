using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;
using static Autobattler.Tests.CapstoneFights;

namespace Autobattler.Tests
{
    /// <summary>
    /// The class capstones (step 5j.3): the 10 built on existing engine pieces (C1); Challenge, Snares and Assassin's Edge, each with
    /// a new piece (C2a); Regrowth, Dominate and Curse Link, which change the fight's rules (C2b). Each acts in a fight, the picked
    /// capstone reaches the fight from the board, and the level-20 pick offers 2 capstones with data for every class. Act 1 never
    /// reaches level 20, so the fights here place their units by hand.
    /// </summary>
    public class CapstoneTests
    {
        private const string CATALOG_PATH = "Assets/Data/Practice/Temp_UnitCatalog.asset";
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";

        [Test]
        public void LastStandTakesOneKillingBlowAimedAtAnAllyNextToIt()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Paladin", 50, 1), 3, 1, ClassCapstone.LastStand), Place(Unit("Ally", 10, 1), 3, 2) },
                new[] { Place(Unit("Brute", SOLID, 100), 3, 3) });

            BattleEvent guard = Of(result, BattleEventType.Guarded, 0).Single();
            BattleEvent paladinHit = Of(result, BattleEventType.Damaged, 0).First(e => e.Tick == guard.Tick);
            BattleEvent allyDied = Of(result, BattleEventType.Died, 1).Single();

            Assert.AreEqual(1, guard.OtherUnitId, "it takes the blow aimed at the ally");
            Assert.AreEqual(49, paladinHit.Amount, "it survives the 100 damage at 1 HP");
            Assert.That(allyDied.Tick, Is.GreaterThan(guard.Tick), "once a fight: the next killing blow lands");
        }

        [Test]
        public void MartyrdomHealsEveryAllyAndOverhealingBecomesAShield()
        {
            BattleResult result = Fight(
                new[]
                {
                    Place(Unit("Cleric", 600, 1), 3, 2, ClassCapstone.Martyrdom),
                    Place(Unit("Hurt", 1000, 1, range: 6), 3, 0).StartingAtHalfHp(),
                    Place(Unit("Whole", 1000, 1, range: 6), 0, 0),
                },
                new[] { Place(Unit("Brute", SOLID, 1000), 3, 3) });

            int fell = Of(result, BattleEventType.Died, 0).Single().Tick;
            BattleEvent healed = Of(result, BattleEventType.Healed, 1).Single(e => e.OtherUnitId == 0);

            Assert.AreEqual(fell, healed.Tick);
            Assert.AreEqual(500, healed.Amount, "the hurt ally heals to full");
            Assert.AreEqual(100, Of(result, BattleEventType.ShieldApplied, 1).Single(e => e.OtherUnitId == 0).Amount, "600 healing, 500 of it used");
            Assert.AreEqual(600, Of(result, BattleEventType.ShieldApplied, 2).Single(e => e.OtherUnitId == 0).Amount, "a whole ally gets it all as a shield");
        }

        [Test]
        public void HallowedGroundKeepsAlliesNextToItFromBeingStunnedRootedFrozenOrCharmed()
        {
            var state = new BattleState(SEED,
                new TeamSetup(new[] { Place(Unit("Cleric", 100, 1), 3, 0, ClassCapstone.HallowedGround), Place(Unit("Near", 100, 1), 3, 1), Place(Unit("Far", 100, 1), 0, 2) }),
                new TeamSetup(new[] { Place(Unit("Enemy", 100, 1), 3, 4) }));

            foreach (StatusKind kind in new[] { StatusKind.Stun, StatusKind.Root, StatusKind.Freeze, StatusKind.Charm })
            {
                Assert.IsTrue(Immunities.BlocksStatus(state, state.Units[1], kind), "an ally next to it ignores " + kind);
                Assert.IsFalse(Immunities.BlocksStatus(state, state.Units[2], kind), "an ally away from it doesn't");
                Assert.IsFalse(Immunities.BlocksStatus(state, state.Units[0], kind), "the Cleric itself doesn't");
            }

            Assert.IsFalse(Immunities.BlocksStatus(state, state.Units[1], StatusKind.Hex), "other statuses still land");
        }

        [Test]
        public void WildGrowthGrowsATreantEvery8SecondsWithAtMost2Alive()
        {
            UnitDefinition treant = Unit("Treant", SOLID, 1);
            BattleResult result = Fight(
                new[] { Place(Unit("Druid", SOLID, 1, range: 6), 3, 0, ClassCapstone.WildGrowth, treant) },
                new[] { Place(Unit("Wall", SOLID, 1), 3, 5) });

            List<BattleEvent> grown = result.Events
                .Where(e => e.Type == BattleEventType.Summoned && e.OtherUnitId == 0 && e.Tick < SimulationRules.SUDDEN_DEATH_START_TICKS).ToList();

            Assert.AreEqual(2, grown.Count, "both treants stand until sudden death, so no third grows");
            Assert.AreEqual(SimulationRules.WILD_GROWTH_TICKS, grown[0].Tick);
            Assert.AreEqual(SimulationRules.WILD_GROWTH_TICKS * 2, grown[1].Tick);
            Assert.That(BattleGrid.Distance(new Cell(3, 0), grown[0].To), Is.EqualTo(1), "next to the Druid");
        }

        [Test]
        public void WildGrowthOnADruidWhoseMoveGrowsATreantGrowsThatOne()
        {
            UnitDefinition ownTreant = Unit("Own treant", 777, 1);
            var grow = new AbilityDefinition("Grow", AbilityTargeting.Self, AbilityEffect.Summon(ownTreant));
            BattleResult result = Fight(
                new[] { Place(Unit("Grove Keeper", SOLID, 1, ability: grow), 3, 0, ClassCapstone.WildGrowth, Unit("Plain treant", 999, 1)) },
                new[] { Place(Unit("Wall", SOLID, 1), 3, 5) });

            BattleEvent grown = result.Events.First(e => e.Type == BattleEventType.Summoned && e.OtherUnitId == 0);

            Assert.AreEqual(777, grown.Amount);
        }

        [Test]
        public void TwinCastFiresTheMoveASecondTimeAtHalfPower()
        {
            var bolt = new AbilityDefinition("Bolt", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 100));
            BattleResult result = Fight(
                new[] { Place(Unit("Wizard", SOLID, 1, range: 6, ability: bolt, maxMana: SimulationRules.MANA_PER_ATTACK), 3, 0, ClassCapstone.TwinCast) },
                new[] { Place(Unit("Wall", SOLID, 1, range: 6), 3, 5) });

            int[] boltHits = Of(result, BattleEventType.Damaged, 1).Where(e => e.OtherUnitId == 0 && e.DamageType == DamageType.Magic).Select(e => e.Amount).Take(4).ToArray();

            CollectionAssert.AreEqual(new[] { 100, 50, 100, 50 }, boltHits, "each cast fires again at half, never a third time");
        }

        [Test]
        public void TwinCastOnARimeBurstFreezesASecondTimeAtHalfTheDuration()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Frostcaller", SOLID, 1, passive: UnitPassive.RimBurst), 3, 2, ClassCapstone.TwinCast) },
                new[] { Place(Unit("Brute", SOLID, 1), 3, 3) });

            List<BattleEvent> freezes = Of(result, BattleEventType.StatusApplied, 1).Where(e => e.Status == StatusKind.Freeze && e.OtherUnitId == 0).ToList();

            Assert.AreEqual(2, freezes.Count, "once a fight, plus its second firing");
            Assert.AreEqual(SimulationRules.RIME_BURST_FREEZE_TICKS, freezes[0].Amount);
            Assert.AreEqual(SimulationRules.RIME_BURST_FREEZE_TICKS / 2, freezes[1].Amount);
            Assert.AreEqual(freezes[0].Tick + SimulationRules.RIME_BURST_FREEZE_TICKS, freezes[1].Tick, "the second freeze fires as the first ends");
        }

        [Test]
        public void BlinkTeleportsAwayFromAnEnemyNextToItEvery4SecondsAtMost()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Wizard", SOLID, 1, range: 6), 3, 2, ClassCapstone.Blink) },
                new[] { Place(Unit("Diver", SOLID, 1), 3, 3) });

            List<BattleEvent> blinks = Of(result, BattleEventType.Moved, 0).ToList();

            Assert.That(blinks.Count, Is.GreaterThanOrEqualTo(2), "the diver keeps catching up");
            Assert.AreEqual(0, blinks[0].Tick, "the enemy starts next to it");
            Assert.That(BattleGrid.Distance(blinks[0].To, new Cell(3, 3)), Is.GreaterThan(1), "it lands away from the enemy");
            for (int i = 1; i < blinks.Count; i++)
            {
                Assert.That(blinks[i].Tick - blinks[i - 1].Tick, Is.GreaterThanOrEqualTo(SimulationRules.BLINK_WAIT_TICKS));
            }
        }

        [TestCase(ClassCapstone.EagleEye, false)]
        [TestCase(ClassCapstone.None, true)]
        public void EagleEyeOnAPassiveRangerShootsAcrossTheWholeBoard(ClassCapstone capstone, bool walks)
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Sharpshooter", SOLID, 1, range: 3, passive: UnitPassive.Deadeye), 0, 0, capstone) },
                new[] { Place(Unit("Far shooter", SOLID, 1, range: 6), 6, 5) });

            int firstShot = Of(result, BattleEventType.Attacked, 0).First().Tick;

            Assert.AreEqual(walks, Of(result, BattleEventType.Moved, 0).Any(e => e.Tick < firstShot));
        }

        [Test]
        public void ShadowStepLeapsBehindTheLowestHpEnemyAfterAKillAndAttacksAtOnce()
        {
            BattleResult result = Fight(
                new[]
                {
                    Place(Unit("Rogue", SOLID, 1000, classId: ClassIds.ROGUE), 3, 2, ClassCapstone.ShadowStep),
                    Place(Unit("Rogue friend", SOLID, 1), 0, 0),
                },
                new[] { Place(Unit("Weak", 10, 1), 3, 3), Place(Unit("Prey", 2000, 1, range: 6), 2, 4), Place(Unit("Tough", 5000, 1, range: 6), 5, 4) });

            int kill = Of(result, BattleEventType.Died, 2).Single().Tick;
            BattleEvent leap = Of(result, BattleEventType.Moved, 0).First(e => e.Tick >= kill);
            BattleEvent attack = Of(result, BattleEventType.Attacked, 0).First(e => e.OtherUnitId == 3);
            BattleEvent hit = Of(result, BattleEventType.Damaged, 3).First(e => e.OtherUnitId == 0);

            Assert.AreEqual(kill, leap.Tick);
            Assert.AreEqual(new Cell(2, 5), leap.To, "behind the prey");
            Assert.AreEqual(kill, attack.Tick, "it attacks at once");
            Assert.IsTrue(hit.IsCrit, "a new target, so the Rogue rule crits");
        }

        [Test]
        public void BloodlustAdds10PercentForEachEnemyFallenNextToIt()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Barbarian", SOLID, 100), 3, 2, ClassCapstone.Bloodlust) },
                new[] { Place(Unit("Weak", 50, 1), 3, 3), Place(Unit("Weak", 50, 1), 2, 3), Place(Unit("Wall", SOLID, 1, range: 6), 3, 5) });

            int bothFell = Of(result, BattleEventType.Died, 1).Concat(Of(result, BattleEventType.Died, 2)).Max(e => e.Tick);
            BattleEvent later = Of(result, BattleEventType.Damaged, 3).First(e => e.OtherUnitId == 0 && e.Tick > bothFell);

            Assert.AreEqual(120, later.Amount);
        }

        [Test]
        public void RampageBasicAttacksHitEveryEnemyNextToIt()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Barbarian", SOLID, 10), 3, 2, ClassCapstone.Rampage) },
                new[] { Place(Unit("Left", SOLID, 1), 2, 3), Place(Unit("Middle", SOLID, 1), 3, 3), Place(Unit("Right", SOLID, 1), 4, 3), Place(Unit("Far", SOLID, 1, range: 6), 3, 5) });

            int firstSwing = Of(result, BattleEventType.Attacked, 0).First().Tick;
            int[] hit = result.Events.Where(e => e.Type == BattleEventType.Damaged && e.OtherUnitId == 0 && e.Tick == firstSwing).Select(e => e.UnitId).OrderBy(id => id).ToArray();

            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, hit);
        }

        [Test]
        public void ChallengeTauntsEnemiesWithin2CellsAtTheStartFor3Seconds()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Paladin", SOLID, 1), 1, 1, ClassCapstone.Challenge), Place(Unit("Ally", SOLID, 1), 3, 2) },
                new[] { Place(Unit("Near", SOLID, 1, range: 6), 3, 3), Place(Unit("Far", SOLID, 1, range: 6), 3, 5) });

            BattleEvent taunt = Of(result, BattleEventType.StatusApplied, 2).Single(e => e.Status == StatusKind.Taunt);
            BattleEvent ended = Of(result, BattleEventType.StatusEnded, 2).Single(e => e.Status == StatusKind.Taunt);

            Assert.AreEqual(0, taunt.Tick, "at the start of the fight");
            Assert.AreEqual(0, taunt.OtherUnitId);
            Assert.AreEqual(SimulationRules.CHALLENGE_TAUNT_TICKS, ended.Tick, "it holds for 3 s");
            Assert.AreEqual(0, Of(result, BattleEventType.Attacked, 2).First().OtherUnitId, "the taunted enemy attacks the Paladin, not the nearer ally");
            Assert.That(Of(result, BattleEventType.StatusApplied, 3).Where(e => e.Status == StatusKind.Taunt), Is.Empty, "3 cells away: no taunt");
            Assert.AreEqual(1, Of(result, BattleEventType.Attacked, 3).First().OtherUnitId, "the untaunted enemy keeps the normal rules");
        }

        [Test]
        public void ChallengeTauntsAgainWhenAShieldOnItBreaks()
        {
            BattleState state = State(
                new[] { Place(Unit("Paladin", SOLID, 1), 3, 2, ClassCapstone.Challenge) },
                new[] { Place(Unit("Near", SOLID, 1), 3, 4), Place(Unit("Far", SOLID, 1), 3, 5) });
            BattleUnit paladin = state.Units[0];
            BattleUnit near = state.Units[1];
            var pending = new PendingEffects(state);
            Challenge.CheckFightStart(state);

            state.Tick = 30;
            paladin.AddShield(10, state.Tick, paladin);
            pending.AddDamage(near, paladin, 5, DamageType.Physical, false);
            pending.ApplyAll();
            Assert.IsFalse(near.Status.IsActive(StatusKind.Taunt, SimulationRules.CHALLENGE_TAUNT_TICKS + 1), "a shield still standing taunts nothing");

            pending.AddDamage(near, paladin, 50, DamageType.Physical, false);
            pending.ApplyAll();

            Assert.AreEqual(0, paladin.Shield);
            Assert.IsTrue(near.Status.IsActive(StatusKind.Taunt, 30 + SimulationRules.CHALLENGE_TAUNT_TICKS), "the re-taunt refreshes the 3 s");
            Assert.IsFalse(near.Status.IsActive(StatusKind.Taunt, 31 + SimulationRules.CHALLENGE_TAUNT_TICKS));
            Assert.AreSame(paladin, Challenge.TaunterOf(state, near));
            Assert.IsNull(Challenge.TaunterOf(state, state.Units[2]), "3 cells away");
        }

        [Test]
        public void ChallengesTauntEndsWhenThePaladinFalls()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Paladin", 10, 1), 1, 1, ClassCapstone.Challenge), Place(Unit("Ally", SOLID, 1), 3, 2) },
                new[] { Place(Unit("Archer", SOLID, 100, range: 6), 3, 3) });

            int fell = Of(result, BattleEventType.Died, 0).Single().Tick;
            BattleEvent ended = Of(result, BattleEventType.StatusEnded, 2).Single(e => e.Status == StatusKind.Taunt);

            Assert.That(fell, Is.LessThan(SimulationRules.CHALLENGE_TAUNT_TICKS));
            Assert.AreEqual(fell, ended.Tick, "the taunt ends with its Paladin");
            Assert.AreEqual(1, Of(result, BattleEventType.Attacked, 2).First(e => e.Tick > fell).OtherUnitId, "then the normal rules");
        }

        [Test]
        public void SnaresSetsTrapsInTheRowAheadOfTheFrontInItsLaneAndTheNextNearerTheCentre()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Ranger", SOLID, 1, range: 6), 1, 0, ClassCapstone.Snares), Place(Unit("Front", SOLID, 1), 5, 2) },
                new[] { Place(Unit("Blocker", SOLID, 1), 2, 3) });

            List<Cell> cells = Of(result, BattleEventType.TrapSet, 0).Select(e => e.To).ToList();
            Assert.That(cells, Is.EqualTo(new[] { new Cell(1, 3), new Cell(3, 3) }), "lane 1, then lane 2 is taken so the nearest empty cell");
            Assert.That(Of(result, BattleEventType.TrapSet, 0).All(e => e.Tick == 0));
        }

        [Test]
        public void SnaresInTheCentreLaneOfTeamBTakesTheLowerNextLane()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Enemy", SOLID, 1), 3, 0) },
                new[] { Place(Unit("Ranger", SOLID, 1, range: 6), 3, 5, ClassCapstone.Snares), Place(Unit("Front", SOLID, 1), 0, 3) });

            Assert.That(Of(result, BattleEventType.TrapSet, 1).Select(e => e.To), Is.EqualTo(new[] { new Cell(3, 2), new Cell(2, 2) }));
        }

        [Test]
        public void TwoSnaresRangersNeverShareACell()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Ranger", SOLID, 1, range: 6), 2, 0, ClassCapstone.Snares), Place(Unit("Ranger 2", SOLID, 1, range: 6), 3, 0, ClassCapstone.Snares) },
                new[] { Place(Unit("Enemy", SOLID, 1), 3, 5) });

            Assert.That(Of(result, BattleEventType.TrapSet, 0).Select(e => e.To), Is.EqualTo(new[] { new Cell(2, 1), new Cell(3, 1) }));
            Assert.That(Of(result, BattleEventType.TrapSet, 1).Select(e => e.To), Is.EqualTo(new[] { new Cell(4, 1), new Cell(1, 1) }));
        }

        [Test]
        public void ASnaresTrapRootsTheFirstEnemyToWalkOntoIt()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Ranger", SOLID, 1, range: 6), 3, 0, ClassCapstone.Snares) },
                new[] { Place(Unit("Walker", SOLID, 1), 3, 5) });

            BattleEvent sprung = result.Events.Single(e => e.Type == BattleEventType.TrapSprung);
            BattleEvent root = Of(result, BattleEventType.StatusApplied, 1).First(e => e.Status == StatusKind.Root);

            Assert.AreEqual(1, sprung.UnitId);
            Assert.AreEqual(0, sprung.OtherUnitId);
            Assert.AreEqual(sprung.Tick, root.Tick);
            Assert.AreEqual(0, root.OtherUnitId);
            Assert.AreEqual(SimulationRules.SNARES_ROOT_TICKS, root.Amount, "rooted for 2 s");
        }

        [Test]
        public void ASnaresTrapSpringsOnceAndOnlyForAnEnemy()
        {
            BattleState state = State(
                new[] { Place(Unit("Ranger", SOLID, 1), 3, 0, ClassCapstone.Snares), Place(Unit("Ally", SOLID, 1), 0, 0) },
                new[] { Place(Unit("First", SOLID, 1), 3, 5), Place(Unit("Second", SOLID, 1), 0, 5) });
            SnareTraps.Set(state);
            var trap = new Cell(3, 1);

            state.Grid.Move(state.Units[1], trap);
            Assert.That(Of(state, BattleEventType.TrapSprung), Is.Empty, "an ally walks over it");
            state.Grid.Move(state.Units[1], new Cell(0, 0));

            state.Grid.Move(state.Units[2], trap);
            Assert.IsTrue(state.Units[2].Status.IsActive(StatusKind.Root, state.Tick + SimulationRules.SNARES_ROOT_TICKS));
            state.Grid.Move(state.Units[2], new Cell(3, 4));

            state.Grid.Move(state.Units[3], trap);
            Assert.IsFalse(state.Units[3].Status.IsActive(StatusKind.Root, state.Tick + 1), "the trap is gone");
            Assert.AreEqual(1, Of(state, BattleEventType.TrapSprung).Count());
            Assert.AreEqual(1, state.Traps.Count, "the other trap still waits");
        }

        [Test]
        public void ASnaresTrapSpringsButCantRootAnImmuneEnemy()
        {
            BattleState state = State(
                new[] { Place(Unit("Ranger", SOLID, 1), 3, 0, ClassCapstone.Snares) },
                new[] { Place(Unit("Cleric", SOLID, 1), 3, 5, ClassCapstone.HallowedGround), Place(Unit("Walker", SOLID, 1), 0, 5) });
            SnareTraps.Set(state);

            state.Grid.Move(state.Units[1], new Cell(3, 2));
            state.Grid.Move(state.Units[2], new Cell(3, 1));

            Assert.AreEqual(2, Of(state, BattleEventType.TrapSprung).Single().UnitId, "the trap is spent");
            Assert.IsFalse(state.Units[2].Status.IsActive(StatusKind.Root, state.Tick + 1), "Hallowed Ground blocks the root");
            Assert.That(Of(state, BattleEventType.StatusApplied), Is.Empty);
        }

        [TestCase(ClassCapstone.AssassinsEdge)]
        [TestCase(ClassCapstone.ShadowStep)]
        public void AssassinsEdgeHitsSkipShieldsAndGuard(ClassCapstone capstone)
        {
            BattleState state = State(
                new[] { Place(Unit("Victim", 100, 1), 3, 0), Place(Unit("Guard", 100, 1, passive: UnitPassive.Guard), 3, 1) },
                new[] { Place(Unit("Rogue", 100, 1, range: 6), 3, 5, capstone) });
            BattleUnit victim = state.Units[0];
            victim.AddShield(50, 0, victim);
            var pending = new PendingEffects(state);

            pending.AddDamage(state.Units[2], victim, 30, DamageType.Physical, false, isBasicAttack: true);
            pending.ApplyAll();

            bool hasEdge = capstone == ClassCapstone.AssassinsEdge;
            Assert.AreEqual(hasEdge, victim.Shield == 50, "the shield stays untouched");
            Assert.AreEqual(hasEdge, victim.Hp == 70, "the whole hit lands on HP");
            Assert.AreEqual(hasEdge, state.Units[1].Hp == 100, "the Guard takes no share");
            Assert.AreEqual(hasEdge, !Of(state, BattleEventType.Guarded).Any());
        }

        [TestCase("Hold On")]
        [TestCase("Death Ward")]
        [TestCase("Undying Rage")]
        [TestCase("Last Stand")]
        public void AnEnemyAssassinsEdgeBringsTo0HpCantBeSaved(string save)
        {
            foreach (ClassCapstone capstone in new[] { ClassCapstone.ShadowStep, ClassCapstone.AssassinsEdge })
            {
                bool rages = save == "Undying Rage";
                BattleState state = State(
                    new[]
                    {
                        Place(Unit("Victim", 100, 1, passive: rages ? UnitPassive.UndyingRage : UnitPassive.None), 3, 0),
                        Place(Unit("Ward", 100, 1, passive: save == "Death Ward" ? UnitPassive.DeathWard : UnitPassive.None), 0, 0),
                        Place(Unit("Paladin", 100, 1), 2, 0, save == "Last Stand" ? ClassCapstone.LastStand : ClassCapstone.None),
                    },
                    new[] { Place(Unit("Rogue", 100, 1, range: 6), 3, 5, capstone) });
                BattleUnit victim = state.Units[0];
                if (rages)
                {
                    victim.Hp = 40;
                }

                if (save == "Hold On")
                {
                    victim.Status.Apply(StatusKind.HoldOn, 0, 100);
                }

                var pending = new PendingEffects(state);
                pending.AddDamage(state.Units[3], victim, 500, DamageType.Physical, false);
                pending.ApplyAll();

                bool hasEdge = capstone == ClassCapstone.AssassinsEdge;
                Assert.AreEqual(hasEdge, victim.Hp <= 0, save + (hasEdge ? " can't save it" : " saves it without the capstone"));
                bool spent = victim.PassiveSpent || state.Units[1].PassiveSpent || state.Units[2].CapstoneSpent;
                Assert.AreEqual(!hasEdge && save != "Hold On", spent, "a save it skips isn't spent");
            }
        }

        /// <summary>The unit falls and leaves the board, as the end of a tick resolves it, and a Druid's thornbush grows.</summary>
        private static void Fall(BattleState state, BattleUnit unit)
        {
            unit.Hp = 0;
            unit.MarkDead();
            state.Grid.Remove(unit);
            DruidThornbush.OnFallen(state, unit);
        }

        [TestCase(ClassCapstone.None)]
        [TestCase(ClassCapstone.AssassinsEdge)]
        public void RegrowthGrowsTheDruidBackFromItsThornbushAfter5SecondsAtHalfHp(ClassCapstone killerCapstone)
        {
            BattleResult result = Fight(
                new[]
                {
                    Place(Unit("Druid", 100, 1, classId: ClassIds.DRUID), 3, 2, ClassCapstone.Regrowth).StartingAtHalfHp(),
                    Place(Unit("Archer", SOLID, 100, range: 6), 0, 0),
                },
                new[] { Place(Unit("Killer", 10, 100), 3, 3, killerCapstone), Place(Unit("Wall", SOLID, 1), 6, 5) });

            int fell = Of(result, BattleEventType.Died, 0).First().Tick;
            BattleEvent thornbush = result.Events.First(e => e.Type == BattleEventType.Summoned && e.OtherUnitId == 0);
            BattleEvent regrew = Of(result, BattleEventType.Regrew, 0).Single();

            Assert.IsTrue(thornbush.IsThornbush, "the Druid's thornbush is where Regrowth grows it back from");
            Assert.AreEqual(fell, thornbush.Tick);
            Assert.AreEqual(new Cell(3, 2), thornbush.To);
            Assert.AreEqual(fell + SimulationRules.REGROWTH_TICKS, regrew.Tick, "5 s later");
            Assert.AreEqual(thornbush.UnitId, regrew.OtherUnitId, "it grows back from its thornbush");
            Assert.AreEqual(new Cell(3, 2), regrew.To, "on the thornbush's cell");
            Assert.AreEqual(50, regrew.Amount, "at half its max HP");
            Assert.IsFalse(result.Units[thornbush.UnitId].IsAlive, "the thornbush is gone");
            Assert.That(Of(result, BattleEventType.Attacked, 0).Any(e => e.Tick > regrew.Tick), "it fights again");
        }

        [Test]
        public void RegrowthStopsWhenItsThornbushFallsFirst()
        {
            BattleState state = State(
                new[] { Place(Unit("Druid", 100, 1, classId: ClassIds.DRUID), 3, 2, ClassCapstone.Regrowth) },
                new[] { Place(Unit("Enemy", 100, 1), 3, 5) });
            BattleUnit druid = state.Units[0];

            Fall(state, druid);
            Fall(state, state.Units[2]);
            state.Tick = SimulationRules.REGROWTH_TICKS;
            Regrowth.Check(state);

            Assert.IsFalse(druid.IsAlive);
            Assert.That(Of(state, BattleEventType.Regrew), Is.Empty);
        }

        [Test]
        public void RegrowthComesBackCleanAndOnlyOnceAFight()
        {
            BattleState state = State(
                new[] { Place(Unit("Druid", 100, 1, ability: BOLT, classId: ClassIds.DRUID), 3, 2, ClassCapstone.Regrowth) },
                new[] { Place(Unit("Enemy", 100, 1), 3, 5) });
            BattleUnit druid = state.Units[0];
            druid.Status.Apply(StatusKind.Stun, 0, 1000);
            druid.AddShield(30, 0, druid);
            druid.GainMana(10, 0);

            Fall(state, druid);
            state.Tick = SimulationRules.REGROWTH_TICKS - 1;
            Regrowth.Check(state);
            Assert.IsFalse(druid.IsAlive, "not before 5 s");

            state.Tick = SimulationRules.REGROWTH_TICKS;
            Regrowth.Check(state);
            Assert.IsTrue(druid.IsAlive);
            Assert.AreEqual(50, druid.Hp);
            Assert.AreEqual(new Cell(3, 2), druid.Cell);
            Assert.IsFalse(state.Grid.IsFree(druid.Cell), "it stands on the board again");
            Assert.IsFalse(state.Units[2].IsAlive, "the thornbush is gone");
            Assert.IsFalse(druid.Status.IsActive(StatusKind.Stun, state.Tick + 1), "no statuses");
            Assert.AreEqual(0, druid.Shield);
            Assert.AreEqual(0, druid.Mana);

            Fall(state, druid);
            Assert.AreEqual(2, Of(state, BattleEventType.Summoned).Count(), "a Druid leaves a thornbush every time it falls");
            state.Tick = SimulationRules.REGROWTH_TICKS * 3;
            Regrowth.Check(state);
            Assert.IsFalse(druid.IsAlive, "but it does not grow back twice");
            Assert.AreEqual(1, Of(state, BattleEventType.Regrew).Count(), "once a fight");
        }

        private static readonly AbilityDefinition BOLT = new AbilityDefinition("Bolt", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 1));

        private static BattleResult DominateFight(bool thrallIsBoss)
        {
            return Fight(
                new[] { Place(Unit("Warlock", SOLID, 1, range: 6, ability: BOLT, maxMana: 40, classId: ClassIds.WARLOCK), 3, 0, ClassCapstone.Dominate) },
                new[]
                {
                    new UnitPlacement(Unit("Thrall", SOLID, 1, range: 6), 1, new Cell(3, 4), isBoss: thrallIsBoss),
                    Place(Unit("Mate", SOLID, 1, range: 6), 6, 5),
                });
        }

        [TestCase(false, SimulationRules.DOMINATE_TICKS)]
        [TestCase(true, SimulationRules.DOMINATE_BOSS_TICKS)]
        public void DominateMakesItsTargetFightForTheWarlocksSideFor2SecondsOrABoss1(bool thrallIsBoss, int ticks)
        {
            BattleResult result = DominateFight(thrallIsBoss);

            BattleEvent dominated = Of(result, BattleEventType.Dominated, 1).First();
            BattleEvent ended = Of(result, BattleEventType.DominateEnded, 1).First();
            int cast = Of(result, BattleEventType.Cast, 0).First().Tick;

            Assert.AreEqual(cast, dominated.Tick, "it lands with the cast's statuses");
            Assert.AreEqual(0, dominated.OtherUnitId);
            Assert.AreEqual(ticks, dominated.Amount);
            Assert.AreEqual(dominated.Tick + ticks, ended.Tick);
            Assert.AreEqual(Team.TeamB, result.Units[1].Team, "it still belongs to its home team");
        }

        [Test]
        public void ADominatedUnitAttacksItsOwnTeamThenComesBack()
        {
            BattleResult result = DominateFight(false);

            BattleEvent dominated = Of(result, BattleEventType.Dominated, 1).First();
            int ended = Of(result, BattleEventType.DominateEnded, 1).First().Tick;
            List<BattleEvent> attacks = Of(result, BattleEventType.Attacked, 1).ToList();

            Assert.That(attacks.Where(e => e.Tick > dominated.Tick && e.Tick <= ended), Is.Not.Empty);
            Assert.That(attacks.Where(e => e.Tick > dominated.Tick && e.Tick <= ended), Has.All.Matches<BattleEvent>(e => e.OtherUnitId == 2),
                "while dominated it attacks its own team's Mate");
            Assert.AreEqual(0, attacks.First(e => e.Tick > ended).OtherUnitId, "then the Warlock again");
            Assert.That(Of(result, BattleEventType.Attacked, 0).Where(e => e.Tick > dominated.Tick && e.Tick <= ended),
                Has.All.Matches<BattleEvent>(e => e.OtherUnitId == 2), "the Warlock leaves it alone meanwhile");
        }

        [Test]
        public void DominatingAnAlreadyDominatedUnitStartsTheTimeOver()
        {
            BattleState state = State(
                new[] { Place(Unit("Warlock", 100, 1), 3, 0, ClassCapstone.Dominate) },
                new[] { Place(Unit("Thrall", 100, 1), 3, 4), Place(Unit("Mate", 100, 1), 0, 5) });
            BattleUnit warlock = state.Units[0];
            BattleUnit thrall = state.Units[1];

            warlock.DominateTarget = thrall;
            Dominate.Land(state);
            state.Tick = 30;
            warlock.DominateTarget = thrall;
            Dominate.Land(state);

            state.Tick = SimulationRules.DOMINATE_TICKS;
            Dominate.EndExpired(state);
            Assert.AreEqual(Team.TeamA, thrall.Team, "the first time no longer ends it");

            state.Tick = 30 + SimulationRules.DOMINATE_TICKS;
            Dominate.EndExpired(state);
            Assert.AreEqual(Team.TeamB, thrall.Team);
            Assert.AreEqual(2, Of(state, BattleEventType.Dominated).Count());
            Assert.AreEqual(1, Of(state, BattleEventType.DominateEnded).Count());
        }

        [Test]
        public void TheFightDoesNotEndWhenATeamsLastUnitIsDominated()
        {
            BattleState state = State(
                new[] { Place(Unit("Warlock", 100, 1), 3, 0, ClassCapstone.Dominate) },
                new[] { Place(Unit("Last", 100, 1), 3, 4) });
            state.Units[0].DominateTarget = state.Units[1];
            Dominate.Land(state);
            Assert.IsTrue(state.HasLivingUnits(Team.TeamB), "it still counts for its home team");

            BattleResult result = Fight(
                new[] { Place(Unit("Warlock", SOLID, 1, range: 6, ability: BOLT, maxMana: 40), 3, 0, ClassCapstone.Dominate) },
                new[] { Place(Unit("Last", SOLID, 1, range: 6), 3, 4) });
            int ended = Of(result, BattleEventType.DominateEnded, 1).First().Tick;

            Assert.That(result.Events.Last().Tick, Is.GreaterThan(ended), "the fight goes on after the Dominate");
        }

        [Test]
        public void ADominateFightIsDeterministic()
        {
            var first = DominateFight(false).Events.Select(e => (e.Type, e.Tick, e.UnitId, e.OtherUnitId, e.Amount)).ToList();
            var second = DominateFight(false).Events.Select(e => (e.Type, e.Tick, e.UnitId, e.OtherUnitId, e.Amount)).ToList();

            Assert.That(first.Any(e => e.Type == BattleEventType.Dominated));
            CollectionAssert.AreEqual(first, second);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CurseLinksAttacksCurseTheirTargetAndTheMoveAlwaysDoes(bool hasCapstone)
        {
            BattleResult result = Fight(
                new[]
                {
                    Place(Unit("Warlock", SOLID, 1, range: 6, ability: BOLT, maxMana: 10, classId: ClassIds.WARLOCK), 3, 0,
                        hasCapstone ? ClassCapstone.CurseLink : ClassCapstone.None),
                },
                new[] { Place(Unit("Enemy", SOLID, 1), 3, 5) });

            List<int> curses = Of(result, BattleEventType.StatusApplied, 1).Where(e => e.Status == StatusKind.Curse && e.OtherUnitId == 0).Select(e => e.Tick).ToList();
            int attack = Of(result, BattleEventType.Attacked, 0).First().Tick;
            int cast = Of(result, BattleEventType.Cast, 0).First().Tick;

            Assert.AreEqual(hasCapstone, curses.Contains(attack), "only Curse Link makes its basic attack Curse");
            Assert.IsTrue(curses.Contains(cast), "its move Curses either way (the Warlock class rule)");
        }

        private static BattleState CursedState(int curseLinkWarlocks)
        {
            var teamA = new List<UnitPlacement> { Place(Unit("Hitter", 100, 1), 0, 0) };
            for (int i = 0; i < curseLinkWarlocks; i++)
            {
                teamA.Add(Place(Unit("Warlock", 100, 1), 2 + i, 0, ClassCapstone.CurseLink));
            }

            BattleState state = State(teamA.ToArray(),
                new[]
                {
                    Place(Unit("Victim", 1000, 1, ability: BOLT), 0, 5), Place(Unit("Cursed", 1000, 1, ability: BOLT), 2, 5),
                    Place(Unit("Cursed too", 1000, 1, ability: BOLT), 4, 5), Place(Unit("Free", 1000, 1, ability: BOLT), 6, 5),
                });
            for (int i = 0; i < 3; i++)
            {
                state.Units[curseLinkWarlocks + 1 + i].Status.Apply(StatusKind.Curse, 0, 100);
            }

            state.Tick = 1;
            return state;
        }

        [Test]
        public void CurseLinkSharesHalfACursedEnemysDamageWithEveryOtherCursedEnemyOnce()
        {
            BattleState state = CursedState(1);
            BattleUnit victim = state.Units[2];
            var pending = new PendingEffects(state);

            pending.AddDamage(state.Units[0], victim, 100, DamageType.Magic, false);
            pending.ApplyAll();

            BattleEvent hit = Of(state, BattleEventType.Damaged).Single(e => e.UnitId == victim.Id);
            List<BattleEvent> shared = Of(state, BattleEventType.Damaged).Where(e => e.IsShared).ToList();

            Assert.That(shared.Select(e => e.UnitId), Is.EquivalentTo(new[] { 3, 4 }), "every other Cursed enemy, not the free one");
            Assert.That(shared, Has.All.Matches<BattleEvent>(e => e.Amount == hit.Amount / 2 && e.DamageType == DamageType.Magic && e.OtherUnitId == 1),
                "half, of the same damage type, from the Warlock");
            Assert.AreEqual(3, Of(state, BattleEventType.Damaged).Count(), "shared damage is never shared again");
            Assert.AreEqual(SimulationRules.MANA_PER_HIT, victim.Mana, "the hit gives mana");
            Assert.AreEqual(0, state.Units[3].Mana, "the share is not a hit: no mana");
        }

        [Test]
        public void TwoCurseLinkWarlocksShareAHitOnce()
        {
            BattleState state = CursedState(2);
            var pending = new PendingEffects(state);

            pending.AddDamage(state.Units[0], state.Units[3], 100, DamageType.Physical, false);
            pending.ApplyAll();

            Assert.AreEqual(1, Of(state, BattleEventType.Damaged).Count(e => e.UnitId == 4));
            Assert.AreEqual(1, Of(state, BattleEventType.Damaged).Count(e => e.UnitId == 5));
        }

        /// <summary>The capstones the unit's events tell of.</summary>
        private static IEnumerable<ClassCapstone> FiredBy(IEnumerable<BattleEvent> events, int unitId)
        {
            return events.Where(e => e.Type == BattleEventType.CapstoneFired && e.UnitId == unitId).Select(e => e.Capstone).Distinct();
        }

        [Test]
        public void ALegendPaladinsLastStandTauntsAgainWhenItBreaksItsShield()
        {
            BattleState state = State(
                new[] { Place(Unit("Paladin", SOLID, 1), 3, 2, ClassCapstone.LastStand, second: ClassCapstone.Challenge), Place(Unit("Ally", 10, 1), 3, 1) },
                new[] { Place(Unit("Near", SOLID, 1), 3, 4) });
            BattleUnit paladin = state.Units[0];
            BattleUnit near = state.Units[2];
            var pending = new PendingEffects(state);
            Challenge.CheckFightStart(state);
            state.Tick = 30;
            paladin.AddShield(5, state.Tick, paladin);

            pending.AddDamage(near, state.Units[1], 100, DamageType.Physical, false);
            pending.ApplyAll();

            Assert.That(FiredBy(state.Events, 0), Is.EquivalentTo(new[] { ClassCapstone.Challenge, ClassCapstone.LastStand }));
            Assert.AreEqual(0, paladin.Shield);
            Assert.IsTrue(near.Status.IsActive(StatusKind.Taunt, state.Tick + SimulationRules.CHALLENGE_TAUNT_TICKS), "the broken shield taunts again");
        }

        [Test]
        public void ALegendRogueHasShadowStepAndAssassinsEdge()
        {
            BattleState state = State(
                new[] { Place(Unit("Rogue", SOLID, 1000), 3, 2, ClassCapstone.ShadowStep, second: ClassCapstone.AssassinsEdge) },
                new[] { Place(Unit("Weak", 10, 1), 3, 3), Place(Unit("Prey", 2000, 1), 1, 5) });
            BattleUnit rogue = state.Units[0];
            BattleUnit weak = state.Units[1];
            weak.AddShield(5, 0, weak);
            var pending = new PendingEffects(state);

            pending.AddDamage(rogue, weak, 100, DamageType.Physical, false, isBasicAttack: true);
            pending.ApplyAll();
            weak.MarkDead();
            state.Grid.Remove(weak);
            ShadowStep.TryLeap(state, rogue);

            Assert.That(FiredBy(state.Events, 0), Is.EquivalentTo(new[] { ClassCapstone.ShadowStep, ClassCapstone.AssassinsEdge }));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ALegendDruidsRegrowthLeavesWildGrowthsTreantAlone(bool treantFallsWhileItWaits)
        {
            BattleState state = State(
                new[]
                {
                    Place(Unit("Druid", 100, 1, classId: ClassIds.DRUID), 3, 1, ClassCapstone.WildGrowth, Unit("Treant", 100, 1),
                        ClassCapstone.Regrowth),
                },
                new[] { Place(Unit("Enemy", 100, 1), 3, 5) });
            BattleUnit druid = state.Units[0];
            WildGrowth.Arm(state);
            state.Tick = SimulationRules.WILD_GROWTH_TICKS;
            WildGrowth.Grow(state);
            BattleUnit treant = state.Units[2];
            int nextTreant = druid.CapstoneReadyTick;

            Fall(state, druid);
            BattleUnit thornbush = state.Units[3];
            if (treantFallsWhileItWaits)
            {
                Fall(state, treant);
            }

            state.Tick += SimulationRules.REGROWTH_TICKS;
            Regrowth.Check(state);

            Assert.IsTrue(druid.IsAlive);
            Assert.AreEqual(thornbush.Id, Of(state, BattleEventType.Regrew).Single().OtherUnitId, "from the thornbush, not the treant");
            Assert.AreEqual(!treantFallsWhileItWaits, treant.IsAlive);
            Assert.That(druid.CapstoneGrown, Is.EqualTo(new[] { treant.Id }), "its treant count carries on");
            Assert.AreEqual(nextTreant, druid.CapstoneReadyTick, "and so does the timer");

            state.Tick = nextTreant;
            WildGrowth.Grow(state);
            Assert.That(druid.CapstoneGrown.Count, Is.EqualTo(2));
        }

        [Test]
        public void ALegendWizardHasTwinCastAndBlink()
        {
            var bolt = new AbilityDefinition("Bolt", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 1));
            BattleResult result = Fight(
                new[]
                {
                    Place(Unit("Wizard", SOLID, 1, range: 6, ability: bolt, maxMana: SimulationRules.MANA_PER_ATTACK), 3, 2, ClassCapstone.TwinCast,
                        second: ClassCapstone.Blink),
                },
                new[] { Place(Unit("Diver", SOLID, 1), 3, 3) });

            Assert.That(FiredBy(result.Events, 0), Is.SupersetOf(new[] { ClassCapstone.TwinCast, ClassCapstone.Blink }));
        }

        [Test]
        public void ALegendClericHasHallowedGroundAndMartyrdom()
        {
            BattleState state = State(
                new[] { Place(Unit("Cleric", 100, 1), 3, 1, ClassCapstone.HallowedGround, second: ClassCapstone.Martyrdom), Place(Unit("Near", 100, 1), 3, 2) },
                new[] { Place(Unit("Enemy", 100, 1), 3, 4) });
            var pending = new PendingEffects(state);

            Immunities.TryApplyNow(state, state.Units[2], state.Units[1], StatusKind.Stun, 20);
            state.Units[0].Hp = 0;
            state.Units[0].MarkDead();
            Martyrdom.OnFallen(state, pending, state.Units[0]);

            Assert.That(FiredBy(state.Events, 0), Is.EquivalentTo(new[] { ClassCapstone.HallowedGround, ClassCapstone.Martyrdom }));
        }

        [Test]
        public void ALegendRangerHasEagleEyeAndSnares()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Ranger", SOLID, 1, range: 3), 0, 0, ClassCapstone.EagleEye, second: ClassCapstone.Snares) },
                new[] { Place(Unit("Far shooter", SOLID, 1, range: 6), 6, 5) });

            Assert.That(FiredBy(result.Events, 0), Is.SupersetOf(new[] { ClassCapstone.EagleEye, ClassCapstone.Snares }));
        }

        [Test]
        public void ALegendWarlockHasDominateAndCurseLink()
        {
            BattleState state = State(
                new[] { Place(Unit("Warlock", 100, 1), 3, 0, ClassCapstone.Dominate, second: ClassCapstone.CurseLink) },
                new[] { Place(Unit("First", 100, 1), 3, 4), Place(Unit("Second", 100, 1), 0, 5) });
            var pending = new PendingEffects(state);
            state.Units[1].Status.Apply(StatusKind.Curse, 0, 100);
            state.Units[2].Status.Apply(StatusKind.Curse, 0, 100);

            pending.AddDamage(state.Units[0], state.Units[1], 20, DamageType.Physical, false);
            pending.ApplyAll();
            state.Units[0].DominateTarget = state.Units[2];
            Dominate.Land(state);

            Assert.That(FiredBy(state.Events, 0), Is.EquivalentTo(new[] { ClassCapstone.Dominate, ClassCapstone.CurseLink }));
        }

        [Test]
        public void ALegendBarbarianHasBloodlustAndRampage()
        {
            BattleResult result = Fight(
                new[] { Place(Unit("Barbarian", SOLID, 100), 3, 2, ClassCapstone.Bloodlust, second: ClassCapstone.Rampage) },
                new[] { Place(Unit("Weak", 50, 1), 3, 3), Place(Unit("Weak", 50, 1), 2, 3), Place(Unit("Wall", SOLID, 1, range: 6), 3, 5) });

            Assert.That(FiredBy(result.Events, 0), Is.SupersetOf(new[] { ClassCapstone.Bloodlust, ClassCapstone.Rampage }));
        }

        [Test]
        public void ALegendBringsBothCapstonesAndItsAscendedClassFromTheBoard()
        {
            UnitDefinition treant = Unit("Treant", 100, 1);
            var options = new PromotionOptions(false, false, true, true, new CapstoneRule(ClassCapstone.TwinCast), new CapstoneRule(ClassCapstone.WildGrowth, treant),
                new[] { UnitClass.Paladin });
            var entries = new List<CatalogEntry>();
            for (int i = 0; i < RunRules.CLASS_COUNT; i++)
            {
                var unitClass = (UnitClass)i;
                entries.Add(new CatalogEntry(unitClass.ToString(), 1, unitClass, options));
            }

            var catalog = new UnitCatalog(entries);
            PrepState prep = null;
            for (int seed = 1; prep == null || !prep.Classes.Contains(UnitClass.Paladin); seed++)
            {
                prep = new PrepState(catalog, seed, 0);
            }

            CatalogEntry entry = catalog.Entries.First(e => prep.Classes.Contains(e.Class) && e.Class != UnitClass.Paladin);

            prep.AcquireUnit(entry, RunRules.LEGEND_LEVEL, 0);
            for (int pick = 0; pick < 3; pick++)
            {
                Assert.AreEqual(PrepResult.Ok, prep.PromoteUnit(Slot.Bench(0), PickOption.First));
            }

            Assert.AreEqual(PrepResult.Ok, prep.AscendUnit(Slot.Bench(0), UnitClass.Paladin));
            prep.MoveUnit(Slot.Bench(0), Slot.Board(new Cell(0, 0)));

            UnitPlacement placement = prep.BuildTeam((id, form) => Unit(id, 100, 1)).Placements[0];

            Assert.AreEqual(ClassCapstone.TwinCast, placement.Capstone);
            Assert.AreEqual(ClassCapstone.WildGrowth, placement.SecondCapstone);
            Assert.AreSame(treant, placement.CapstoneUnit, "the second capstone's treant");
            Assert.AreEqual(ClassIds.PALADIN, placement.AscendedClass);
        }

        [Test]
        public void ThePickedCapstoneReachesTheFightFromTheBoard()
        {
            UnitDefinition treant = Unit("Treant", 100, 1);
            var options = new PromotionOptions(false, false, true, true, new CapstoneRule(ClassCapstone.TwinCast), new CapstoneRule(ClassCapstone.WildGrowth, treant));
            var entry = new CatalogEntry("Druid", 1, UnitClass.Druid, options);
            var entries = new List<CatalogEntry> { entry };
            for (int i = 0; i < RunRules.CLASS_COUNT; i++)
            {
                if ((UnitClass)i != UnitClass.Druid)
                {
                    entries.Add(new CatalogEntry(((UnitClass)i).ToString(), 1, (UnitClass)i));
                }
            }

            var prep = new PrepState(new UnitCatalog(entries), 1, 0);
            int level = RunRules.PickLevel(PromotionPick.Capstone);
            prep.AcquireUnit(entry, level, 0);
            prep.AcquireUnit(entry, level, 0);
            Assert.AreEqual(PrepResult.Ok, prep.PromoteUnit(Slot.Bench(0), PickOption.First));
            Assert.AreEqual(PrepResult.Ok, prep.PromoteUnit(Slot.Bench(0), PickOption.First));
            Assert.AreEqual(PrepResult.Ok, prep.PromoteUnit(Slot.Bench(0), PickOption.Second));
            prep.MoveUnit(Slot.Bench(0), Slot.Board(new Cell(0, 0)));
            prep.MoveUnit(Slot.Bench(1), Slot.Board(new Cell(1, 0)));

            TeamSetup team = prep.BuildTeam((id, form) => Unit(id, 100, 1));

            Assert.AreEqual(ClassCapstone.WildGrowth, team.Placements[0].Capstone, "the picked capstone");
            Assert.AreSame(treant, team.Placements[0].CapstoneUnit);
            Assert.AreEqual(ClassCapstone.None, team.Placements[1].Capstone, "a copy that hasn't picked");
        }

        [TestCase(UnitClass.Paladin, ClassCapstone.LastStand, ClassCapstone.Challenge)]
        [TestCase(UnitClass.Rogue, ClassCapstone.ShadowStep, ClassCapstone.AssassinsEdge)]
        [TestCase(UnitClass.Druid, ClassCapstone.WildGrowth, ClassCapstone.Regrowth)]
        [TestCase(UnitClass.Wizard, ClassCapstone.TwinCast, ClassCapstone.Blink)]
        [TestCase(UnitClass.Cleric, ClassCapstone.HallowedGround, ClassCapstone.Martyrdom)]
        [TestCase(UnitClass.Ranger, ClassCapstone.EagleEye, ClassCapstone.Snares)]
        [TestCase(UnitClass.Warlock, ClassCapstone.Dominate, ClassCapstone.CurseLink)]
        [TestCase(UnitClass.Barbarian, ClassCapstone.Bloodlust, ClassCapstone.Rampage)]
        public void TheLevel20PickOffersTheClasssBuiltCapstones(UnitClass unitClass, ClassCapstone first, ClassCapstone second)
        {
            GameTextTable table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));
            var catalog = AssetDatabase.LoadAssetAtPath<UnitCatalogAsset>(CATALOG_PATH);
            List<CatalogEntry> entries = catalog.BuildCatalog().Entries.Where(e => e.Class == unitClass).ToList();
            Assert.That(entries, Is.Not.Empty);

            foreach (CatalogEntry entry in entries)
            {
                int cards = new[] { PickOption.First, PickOption.Second }.Count(option => entry.Options.Has(PromotionPick.Capstone, PickOption.First, option));
                Assert.AreEqual(2, cards, entry.Id);
                Assert.AreEqual(first, entry.Options.CapstoneOf(PickOption.First).Kind, entry.Id);
                Assert.AreEqual(second, entry.Options.CapstoneOf(PickOption.Second).Kind, entry.Id);
            }

            foreach (PickOption option in new[] { PickOption.First, PickOption.Second })
            {
                CapstoneCatalogAsset.Capstone capstone = catalog.Capstones.Get(unitClass, option);
                Assert.IsNotNull(capstone, option.ToString());
                Assert.That(table.Get(capstone.NameKey, GameTextTable.FALLBACK_LANGUAGE), Does.Not.StartWith("#"), capstone.NameKey);
                Assert.That(table.Get(capstone.LineKey, GameTextTable.FALLBACK_LANGUAGE), Does.Not.StartWith("#"), capstone.LineKey);
            }

            Assert.AreEqual(first == ClassCapstone.WildGrowth, entries[0].Options.CapstoneOf(PickOption.First).GrownUnit != null, "only Wild Growth grows a unit");
        }
    }
}
