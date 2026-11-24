using System;
using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.ShapeUnits;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// Lane and row areas: damage that hits every enemy in its target's column (lane) or in its target's row, on top of the
    /// radius area. The caster is unit 0 at (3, 0) with an ally behind it at (3, 1); the enemy statues are 2 at (3, 3), the
    /// caster's target, 3 at (3, 5) in the same lane, 4 at (4, 3) in the same row and 5 at (0, 4) in neither.
    /// </summary>
    public class AreaDamageTests
    {
        private const int CASTER = 0;
        private const int TARGET = 2;
        private const int SAME_LANE = 3;
        private const int SAME_ROW = 4;
        private const int DAMAGE = 50;

        private static BattleResult Cast(AbilityDefinition ability, int casterRank = 1, int statueArmor = 0)
        {
            TeamSetup teamA = TeamOf(Place(Caster(ability), 3, 0, casterRank), Place(Statue(), 3, 1));
            TeamSetup teamB = TeamOf(Place(Statue(armor: statueArmor), 3, 3), Place(Statue(armor: statueArmor), 3, 5), Place(Statue(armor: statueArmor), 4, 3), Place(Statue(armor: statueArmor), 0, 4));
            return Fight(teamA, teamB);
        }

        private static System.Collections.Generic.List<BattleEvent> CastHits(BattleResult result)
        {
            BattleEvent cast = EventsOf(result, BattleEventType.Cast, CASTER).First();
            return EventsOf(result, BattleEventType.Damaged).Where(e => e.Tick == cast.Tick && e.OtherUnitId == CASTER).ToList();
        }

        [Test]
        public void ALaneAbilityHitsEveryEnemyInItsTargetsLaneAndNoOneElse()
        {
            BattleResult result = Cast(LaneBolt(DAMAGE));

            BattleEvent cast = EventsOf(result, BattleEventType.Cast, CASTER).First();
            var hits = CastHits(result);

            Assert.That(cast.Tick, Is.EqualTo(FIRST_CAST_TICK));
            Assert.That(cast.OtherUnitId, Is.EqualTo(TARGET));
            Assert.That(hits.Select(e => e.UnitId), Is.EqualTo(new[] { TARGET, SAME_LANE }), "the statues in column 3, in unit order; not the ally in the same lane");
            Assert.That(hits.All(e => e.Amount == DAMAGE && e.DamageType == DamageType.Magic), Is.True);
        }

        [Test]
        public void ARowAbilityHitsEveryEnemyInItsTargetsRowAndNoOneElse()
        {
            BattleResult result = Cast(RowVolley(DAMAGE));

            var hits = CastHits(result);

            Assert.That(hits.Select(e => e.UnitId), Is.EqualTo(new[] { TARGET, SAME_ROW }), "the statues in row 3; not the one in row 5 of the same lane, nor the one in row 4");
            Assert.That(hits.All(e => e.Amount == DAMAGE && e.DamageType == DamageType.Physical), Is.True);
        }

        [Test]
        public void LaneAndRowDamageIsCutByArmorOrMagicResistLikeAnyOther()
        {
            BattleResult rowResult = Cast(RowVolley(DAMAGE), statueArmor: 100);

            Assert.That(CastHits(rowResult).All(e => e.Amount == DAMAGE / 2), Is.True, "100 armor halves 50 physical damage");
        }

        [Test]
        public void LaneAndRowDamageScaleWithTheCastersRank()
        {
            BattleResult result = Cast(LaneBolt(DAMAGE), casterRank: 2);

            Assert.That(CastHits(result).All(e => e.Amount == SimulationRules.ScaleByRank(DAMAGE, 2)), Is.True);
        }

        [Test]
        public void ALaneAbilityFollowsTheLaneOfItsTarget()
        {
            // The nearest enemy is the statue at (0, 3), so the bolt hits column 0 (units 1 and 2) and spares the statue at (6, 4).
            TeamSetup teamA = TeamOf(Place(Caster(LaneBolt(DAMAGE)), 3, 0));
            TeamSetup teamB = TeamOf(Place(Statue(), 0, 3), Place(Statue(), 0, 5), Place(Statue(), 6, 4));

            BattleResult result = Fight(teamA, teamB);

            var firstCastHits = EventsOf(result, BattleEventType.Damaged).Where(e => e.Tick == FIRST_CAST_TICK && e.OtherUnitId == CASTER).Select(e => e.UnitId);
            Assert.That(firstCastHits, Is.EqualTo(new[] { 1, 2 }));
        }

        [Test]
        public void AnAreaOtherThanRadiusTakesNoRadius()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => AbilityEffect.Damage(DamageType.Magic, DAMAGE, radius: 1, area: AbilityArea.Lane));
            Assert.Throws<ArgumentOutOfRangeException>(() => AbilityEffect.Damage(DamageType.Physical, DAMAGE, radius: 2, area: AbilityArea.Row));
            Assert.That(AbilityEffect.Damage(DamageType.Magic, DAMAGE, radius: 1).Area, Is.EqualTo(AbilityArea.Radius));
        }

        [Test]
        public void AnAreaFightPlaysOutTheSameEveryTime()
        {
            uint lane = EventHash.Compute(Cast(LaneBolt(DAMAGE)).Events);
            uint row = EventHash.Compute(Cast(RowVolley(DAMAGE)).Events);

            Assert.That(EventHash.Compute(Cast(LaneBolt(DAMAGE)).Events), Is.EqualTo(lane));
            Assert.That(EventHash.Compute(Cast(RowVolley(DAMAGE)).Events), Is.EqualTo(row));
            Assert.That(lane, Is.Not.EqualTo(row));
        }
    }
}
