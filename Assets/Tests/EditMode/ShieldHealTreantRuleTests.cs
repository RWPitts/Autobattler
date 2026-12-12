using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// Step 5j.2 H2: immunity, cleanse and the mana block, and the rules the level-14 shield, heal and treant upgrades add
    /// (Steadfast Line, Spear Wall, Blinding Light, Cleansing Halo, Smite, Hold On, Choking Fog, Snaring Saplings, Heartwood).
    /// The shielder or healer is unit 0 unless a test says otherwise.
    /// </summary>
    public class ShieldHealTreantRuleTests
    {
        private const int NEVER_FULL = 100000;
        private const int BIG_SHIELD = 100000;
        private static readonly AbilityDefinition HOLD_MANA = new AbilityDefinition("Hold", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 1));

        /// <summary>A unit that casts its move once, at its first action (tick 10 with the default attack interval).</summary>
        private static UnitDefinition Caster(AbilityDefinition move, int attackInterval = SimulationRules.DEFAULT_ATTACK_INTERVAL)
        {
            return new UnitDefinition("Caster", TestUnits.BIG_HP, 1, attackRange: 6, attackInterval: attackInterval, critEvery: 0, maxMana: NEVER_FULL,
                ability: move.WithTrigger(AbilityTrigger.FightStart));
        }

        private static UnitDefinition Shielder(AbilityTargeting targeting, AbilityRider rider, int riderAmount = 0)
        {
            return Caster(new AbilityDefinition("Shield", targeting, AbilityEffect.Shield(BIG_SHIELD)).WithRider(rider, riderAmount));
        }

        /// <summary>An enemy that casts its move at tick 1, before the shields of tick 10.</summary>
        private static UnitDefinition QuickCaster(params AbilityEffect[] effects)
        {
            return Caster(new AbilityDefinition("Quick", AbilityTargeting.CurrentTarget, effects), attackInterval: 2);
        }

        private static int TickOf(BattleResult result, BattleEventType type, int unitId)
        {
            return EventsOf(result, type, unitId).First().Tick;
        }

        private static BattleState StateWithShieldOn(AbilityRider rider, int riderAmount, out BattleUnit unit)
        {
            var state = new BattleState(1, TeamOf(Place(Shielder(AbilityTargeting.Self, rider, riderAmount), 3, 1)), TeamOf(Place(TestUnits.Turret(), 3, 4)));
            unit = state.Units[0];
            unit.AddShield(50, 0, unit);
            return state;
        }

        [TestCase(Immunity.Stun, StatusKind.Stun)]
        [TestCase(Immunity.Root, StatusKind.Root)]
        [TestCase(Immunity.Freeze, StatusKind.Freeze)]
        [TestCase(Immunity.Charm, StatusKind.Charm)]
        public void AnImmuneUnitIgnoresTheStatusAndLosesTheOneItHad(Immunity flag, StatusKind kind)
        {
            BattleState state = StateWithShieldOn(AbilityRider.ShieldImmunity, (int)flag, out BattleUnit unit);
            unit.Status.Apply(kind, 0, 100);
            unit.Status.Apply(StatusKind.Hex, 0, 100);

            Assert.IsTrue(Immunities.BlocksStatus(state, unit, kind));
            Assert.IsFalse(Immunities.BlocksStatus(state, unit, StatusKind.Hex), "only its own set");
            Assert.IsFalse(Immunities.BlocksPush(state, unit));
            Assert.IsFalse(Immunities.TryApplyNow(state, unit, unit, kind, 20));

            Immunities.ClearImmuneStatuses(state);
            Assert.IsFalse(unit.Status.IsActive(kind, 0), "the status it had ends");
            Assert.IsTrue(unit.Status.IsActive(StatusKind.Hex, 0), "a status it isn't immune to stays");
            Assert.That(state.Events.Where(e => e.Type == BattleEventType.StatusEnded).Select(e => e.Status), Is.EqualTo(new[] { kind }));

            unit.FadeShield();
            Assert.IsFalse(Immunities.BlocksStatus(state, unit, kind), "only while the shield holds");
        }

        [Test]
        public void AnImmuneUnitIsNotPushed()
        {
            AbilityDefinition push = new AbilityDefinition("Push", AbilityTargeting.CurrentTarget, AbilityEffect.Push(1));
            TeamSetup Enemies() => TeamOf(Place(Caster(push, attackInterval: 40), 3, 3));

            BattleResult immune = Fight(TeamOf(Place(Shielder(AbilityTargeting.Self, AbilityRider.ShieldImmunity, (int)Immunity.Push), 3, 2)), Enemies());
            BattleResult plain = Fight(TeamOf(Place(Shielder(AbilityTargeting.Self, AbilityRider.None), 3, 2)), Enemies());

            Assert.IsEmpty(EventsOf(immune, BattleEventType.Moved, 0).Where(e => e.IsForced));
            Assert.AreEqual(1, EventsOf(plain, BattleEventType.Moved, 0).Count(e => e.IsForced), "the push lands on an unshielded unit");
        }

        [Test]
        public void SteadfastLineKeepsShieldedAlliesFromStunsAndEndsTheStunTheyHad()
        {
            UnitDefinition stunner = QuickCaster(AbilityEffect.Stun(200));
            AbilityDefinition stunLater = new AbilityDefinition("Stun", AbilityTargeting.CurrentTarget, AbilityEffect.Stun(40));
            UnitDefinition steadfast = Shielder(AbilityTargeting.SelfAndRowAllies, AbilityRider.ShieldImmunity, (int)(Immunity.Stun | Immunity.Root));

            BattleResult early = Fight(TeamOf(Place(steadfast, 0, 2), Place(TestUnits.Turret(), 3, 2)), TeamOf(Place(stunner, 3, 3)));
            BattleResult late = Fight(TeamOf(Place(steadfast, 0, 2), Place(TestUnits.Turret(), 3, 2)), TeamOf(Place(Caster(stunLater, 40), 3, 3)));

            int shield = TickOf(early, BattleEventType.ShieldApplied, 1);
            Assert.Less(TickOf(early, BattleEventType.StatusApplied, 1), shield, "stunned first");
            Assert.AreEqual(shield, EventsOf(early, BattleEventType.StatusEnded, 1).Single(e => e.Status == StatusKind.Stun).Tick, "the stun ends as the shield lands");
            Assert.That(EventsOf(late, BattleEventType.Cast, 2), Is.Not.Empty, "the stun was cast while the shield held");
            Assert.IsEmpty(EventsOf(late, BattleEventType.StatusApplied, 1), "a new stun is ignored");
        }

        [Test]
        public void ACleanseEndsStunRootFreezeAndPoisonButNotHex()
        {
            var state = new BattleState(1, TeamOf(Place(TestUnits.Turret(), 3, 1)), TeamOf(Place(TestUnits.Turret(), 3, 4)));
            BattleUnit unit = state.Units[0];
            foreach (StatusKind kind in new[] { StatusKind.Stun, StatusKind.Root, StatusKind.Freeze, StatusKind.Hex })
            {
                unit.Status.Apply(kind, 0, 100);
            }

            unit.Poison.Start(state.Units[1], 10, 0);
            Cleanse.Apply(state, state.Units[1], unit);

            Assert.IsFalse(unit.Status.CannotAct(0) || !unit.Status.CanMove(0), "no stun, freeze or root");
            Assert.IsTrue(unit.Status.IsHexed(0), "a hex stays");
            Assert.IsFalse(unit.Poison.IsActive(0));
            Assert.IsFalse(unit.IsHealingCut(0), "the poison's half healing goes with it");
            Assert.AreEqual(3, state.Events.Count(e => e.Type == BattleEventType.StatusEnded));
            Assert.AreEqual(1, state.Events.Count(e => e.Type == BattleEventType.PoisonEnded));
            BattleEvent cleansed = state.Events.Single(e => e.Type == BattleEventType.Cleansed);
            Assert.AreEqual(unit.Id, cleansed.UnitId, "one Cleansed event for the freed unit");
            Assert.AreEqual(state.Units[1].Id, cleansed.OtherUnitId, "and the unit that cleansed it");
        }

        [Test]
        public void ACleanseWithNothingToRemoveTellsNothing()
        {
            var state = new BattleState(1, TeamOf(Place(TestUnits.Turret(), 3, 1)), TeamOf(Place(TestUnits.Turret(), 3, 4)));
            BattleUnit unit = state.Units[0];
            unit.Status.Apply(StatusKind.Hex, 0, 100);

            Cleanse.Apply(state, state.Units[1], unit);
            bool removed = Cleanse.RemoveOne(state, state.Units[1], unit);

            Assert.IsFalse(removed, "a hex is not cleansed");
            Assert.IsEmpty(state.Events.Where(e => e.Type == BattleEventType.Cleansed));
        }

        [Test]
        public void MendsCleanseTellsOneCleansedEventPerEffectItRemoves()
        {
            var state = new BattleState(1, TeamOf(Place(TestUnits.Turret(), 3, 1)), TeamOf(Place(TestUnits.Turret(), 3, 4)));
            BattleUnit unit = state.Units[0];
            unit.Status.Apply(StatusKind.Stun, 0, 100);
            unit.Status.Apply(StatusKind.Root, 0, 100);

            Assert.IsTrue(Cleanse.RemoveOne(state, state.Units[1], unit));
            Assert.AreEqual(1, state.Events.Count(e => e.Type == BattleEventType.Cleansed), "the stun went, the root stays");
            Assert.IsTrue(Cleanse.RemoveOne(state, state.Units[1], unit));
            Assert.AreEqual(2, state.Events.Count(e => e.Type == BattleEventType.Cleansed));
            Assert.IsFalse(Cleanse.RemoveOne(state, state.Units[1], unit));
            Assert.AreEqual(2, state.Events.Count(e => e.Type == BattleEventType.Cleansed), "nothing left, nothing told");
        }

        [Test]
        public void AStatusThatRunsOutIsNotACleanse()
        {
            UnitDefinition stunner = QuickCaster(AbilityEffect.Stun(20));
            BattleResult result = Fight(TeamOf(Place(TestUnits.Turret(), 3, 2)), TeamOf(Place(stunner, 3, 3)));

            Assert.That(EventsOf(result, BattleEventType.StatusEnded, 0).Any(e => e.Status == StatusKind.Stun), "the stun wore off");
            Assert.IsEmpty(result.Events.Where(e => e.Type == BattleEventType.Cleansed));
        }

        [Test]
        public void CleansingHaloCleansTheAlliesItShields()
        {
            UnitDefinition enemy = QuickCaster(AbilityEffect.Stun(200), AbilityEffect.Poison(10, 0));
            BattleResult result = Fight(
                TeamOf(Place(Shielder(AbilityTargeting.SelfAndRowAllies, AbilityRider.ShieldCleanse), 0, 2), Place(TestUnits.Turret(), 3, 2)),
                TeamOf(Place(enemy, 3, 3)));

            int shield = TickOf(result, BattleEventType.ShieldApplied, 1);
            Assert.AreEqual(shield, EventsOf(result, BattleEventType.StatusEnded, 1).Single(e => e.Status == StatusKind.Stun).Tick);
            Assert.AreEqual(shield, TickOf(result, BattleEventType.PoisonEnded, 1));
            BattleEvent cleansed = EventsOf(result, BattleEventType.Cleansed, 1).First();
            Assert.AreEqual(shield, cleansed.Tick, "told as the shield lands");
            Assert.AreEqual(0, cleansed.OtherUnitId, "by the Halo's giver");
        }

        [Test]
        public void AManaBlockedUnitGainsNoManaUntilTheBlockEnds()
        {
            var state = new BattleState(1, TeamOf(Place(Caster(HOLD_MANA), 3, 1)), TeamOf(Place(TestUnits.Turret(), 3, 4)));
            BattleUnit unit = state.Units[0];
            unit.Status.Apply(StatusKind.ManaBlock, 0, 40);

            unit.GainMana(10, 40);
            unit.FillMana(40);
            Assert.AreEqual(0, unit.Mana, "no mana while blocked");
            unit.GainMana(10, 41);
            Assert.AreEqual(10, unit.Mana, "mana again once it ends");
        }

        [Test]
        public void ChokingFogsManaBlockDelaysThePoisonedEnemysCast()
        {
            AbilityEffect poison = AbilityEffect.Poison(10, 0, AbilityArea.Row);
            AbilityDefinition fog = new AbilityDefinition("Fog", AbilityTargeting.CurrentTarget, poison, AbilityEffect.ManaBlock(SimulationRules.POISON_TICKS, area: AbilityArea.Row));
            AbilityDefinition plain = new AbilityDefinition("Plain", AbilityTargeting.CurrentTarget, poison);
            TeamSetup Enemies() => TeamOf(Place(TestUnits.Shooter(maxMana: 30, ability: HOLD_MANA), 3, 4));

            BattleResult blocked = Fight(TeamOf(Place(Caster(fog), 3, 1)), Enemies());
            BattleResult control = Fight(TeamOf(Place(Caster(plain), 3, 1)), Enemies());

            BattleEvent block = EventsOf(blocked, BattleEventType.StatusApplied, 1).Single(e => e.Status == StatusKind.ManaBlock);
            Assert.AreEqual(TickOf(blocked, BattleEventType.PoisonApplied, 1), block.Tick, "for the poison's duration");
            Assert.AreEqual(SimulationRules.POISON_TICKS, block.Amount);
            Assert.Less(TickOf(control, BattleEventType.Cast, 1), block.Tick + block.Amount, "unblocked, it casts during the poison");
            Assert.Greater(TickOf(blocked, BattleEventType.Cast, 1), block.Tick + block.Amount, "blocked, only after it");
        }

        [Test]
        public void SpearWallsShieldGivesThornsAgainstMeleeHits()
        {
            BattleResult result = Fight(
                TeamOf(Place(Shielder(AbilityTargeting.SelfAndRowAllies, AbilityRider.ShieldThorns), 0, 2), Place(TestUnits.Turret(), 3, 2)),
                TeamOf(Place(TestUnits.Melee(), 3, 3)));

            int shield = TickOf(result, BattleEventType.ShieldApplied, 1);
            var thorns = EventsOf(result, BattleEventType.Damaged, 2).Where(e => e.IsThorns).ToList();
            Assert.That(thorns, Is.Not.Empty);
            Assert.That(thorns.Select(e => e.Tick), Is.All.GreaterThanOrEqualTo(shield), "only while the shield holds");
            Assert.That(thorns.Select(e => e.Amount), Is.All.EqualTo(TraitRules.DRUID_THORNBUSH_THORNS), "the thornbush's, at rank 1");
            Assert.That(thorns.Select(e => e.OtherUnitId), Is.All.EqualTo(1), "the shielded ally's Thorns");
        }

        [Test]
        public void BlindingLightCharmsTheFirstEnemyToHitTheShieldedAllyOncePerShield()
        {
            BattleResult result = Fight(
                TeamOf(Place(Shielder(AbilityTargeting.SelfAndRowAllies, AbilityRider.ShieldCharm, 30), 0, 2), Place(TestUnits.Turret(), 3, 2)),
                TeamOf(Place(TestUnits.Melee(), 3, 3)));

            BattleEvent charm = EventsOf(result, BattleEventType.StatusApplied, 2).Single(e => e.Status == StatusKind.Charm);
            Assert.AreEqual(0, charm.OtherUnitId, "from the shield's giver");
            Assert.AreEqual(30, charm.Amount);
            Assert.GreaterOrEqual(charm.Tick, TickOf(result, BattleEventType.ShieldApplied, 1));
        }

        [Test]
        public void SmiteSendsTheOverhealingIntoTheEnemyNearestTheHealedAlly()
        {
            AbilityDefinition smite = new AbilityDefinition("Smite", AbilityTargeting.MostHurtAlly, AbilityEffect.Heal(800)).WithRider(AbilityRider.OverhealSmite, 0);
            UnitPlacement hurt = Place(TestUnits.Turret(maxHp: 1000), 3, 2).StartingAtHalfHp();
            BattleResult result = Fight(TeamOf(Place(Caster(smite, attackInterval: 2), 0, 0), hurt), TeamOf(Place(TestUnits.Turret(), 3, 3), Place(TestUnits.Turret(), 6, 5)));

            int heal = EventsOf(result, BattleEventType.Healed, 1).Single(e => e.OtherUnitId == 0).Tick;
            BattleEvent smitten = EventsOf(result, BattleEventType.Damaged).Single(e => e.OtherUnitId == 0 && e.DamageType == DamageType.Magic);
            Assert.AreEqual(2, smitten.UnitId, "the enemy nearest the healed ally");
            Assert.AreEqual(300, smitten.Amount, "800 healing on 500 missing HP");
            Assert.AreEqual(heal + 1, smitten.Tick, "it lands with the next tick's damage");
        }

        [Test]
        public void HoldOnKeepsTheHealedAllyAtOneHpForItsWindow()
        {
            AbilityDefinition mend = new AbilityDefinition("Mend", AbilityTargeting.MostHurtAlly, AbilityEffect.Heal(100));
            TeamSetup Allies(AbilityDefinition move) => TeamOf(Place(Caster(move, attackInterval: 2), 0, 0), Place(TestUnits.Turret(maxHp: 1000), 3, 2).StartingAtHalfHp());
            TeamSetup Enemies() => TeamOf(Place(TestUnits.Turret(attackDamage: 5000), 3, 3));

            BattleResult held = Fight(Allies(mend.WithRider(AbilityRider.HoldOn, 30)), Enemies());
            BattleResult control = Fight(Allies(mend), Enemies());

            BattleEvent holdOn = EventsOf(held, BattleEventType.StatusApplied, 1).Single(e => e.Status == StatusKind.HoldOn);
            int firstBlow = TickOf(control, BattleEventType.Died, 1);
            Assert.LessOrEqual(firstBlow, holdOn.Tick + holdOn.Amount, "the blow falls inside the window");
            Assert.Greater(TickOf(held, BattleEventType.Died, 1), holdOn.Tick + holdOn.Amount, "it falls only after the window");
            Assert.IsEmpty(EventsOf(held, BattleEventType.Saved), "no heal with it");
        }

        [Test]
        public void ASnaringTreantRootsTheFirstEnemyThatComesNextToItOnce()
        {
            var treant = new UnitDefinition("Snaring Treant", TestUnits.BIG_HP, 1, critEvery: 0, maxMana: 0, passive: UnitPassive.SnaringRoots);
            BattleResult result = Fight(TeamOf(Place(treant, 3, 2)), TeamOf(Place(TestUnits.Melee(), 3, 5), Place(TestUnits.Melee(), 2, 5)));

            BattleEvent root = EventsOf(result, BattleEventType.StatusApplied).Single(e => e.Status == StatusKind.Root);
            Assert.AreEqual(0, root.OtherUnitId);
            Assert.AreEqual(SimulationRules.SNARING_ROOT_TICKS, root.Amount);
        }

        [Test]
        public void AFallenHeartwoodOakHealsEveryAllyInItsLaneAndGuardsLikeGuard()
        {
            var oak = new UnitDefinition("Heartwood Oak", 10, 1, critEvery: 0, maxMana: 0, passive: UnitPassive.Heartwood);
            UnitPlacement Hurt(int column, int row) => Place(TestUnits.Turret(maxHp: 1000), column, row).StartingAtHalfHp();
            TeamSetup allies = TeamOf(Place(oak, 3, 2), Hurt(3, 1), Hurt(3, 0), Hurt(2, 1));

            BattleResult result = Fight(allies, TeamOf(Place(TestUnits.Turret(attackDamage: 1000), 3, 3)));
            var state = new BattleState(1, allies, TeamOf(Place(TestUnits.Turret(), 3, 4)));

            int fell = TickOf(result, BattleEventType.Died, 0);
            var heals = EventsOf(result, BattleEventType.Healed).Where(e => e.OtherUnitId == 0 && e.Tick == fell).ToList();
            Assert.That(heals.Select(e => e.UnitId), Is.EquivalentTo(new[] { 1, 2 }), "its lane only");
            Assert.That(heals.Select(e => e.Amount), Is.All.EqualTo(1000 * SimulationRules.HEARTWOOD_HEAL_PERCENT / 100));
            Assert.AreSame(state.Units[0], PassiveRules.FindGuard(state, state.Units[1]), "it guards the ally behind it");
        }
    }
}
