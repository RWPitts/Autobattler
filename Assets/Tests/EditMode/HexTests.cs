using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Autobattler.Simulation.Tests.ShapeUnits;
using static Autobattler.Simulation.Tests.TestSupport;

namespace Autobattler.Simulation.Tests
{
    /// <summary>
    /// Hex: the target's armor and magic resist are halved (integer division) for 100 ticks. Casting again refreshes the time and does
    /// not stack. The cast does no damage. The Hexer is unit 0 at (3, 0) and casts at ticks 90, 210 and so on; the Hitter, unit 1,
    /// hits for 100 on ticks 10, 30, 50 and so on; the statue, unit 2, has 41 armor and 21 magic resist.
    /// </summary>
    public class HexTests
    {
        private const int HEXER = 0;
        private const int HITTER = 1;
        private const int STATUE = 2;
        private const int ARMOR = 41;
        private const int MAGIC_RESIST = 21;

        private static BattleResult HexedStatue(UnitDefinition hitter, int hexerInterval = 60)
        {
            TeamSetup teamA = TeamOf(Place(Caster(Hex(), attackInterval: hexerInterval), 3, 0), Place(hitter, 4, 0));
            TeamSetup teamB = TeamOf(Place(Statue(armor: ARMOR, magicResist: MAGIC_RESIST), 3, 3));
            return Fight(teamA, teamB);
        }

        private static Dictionary<int, int> HitterDamageByTick(BattleResult result)
        {
            return EventsOf(result, BattleEventType.Damaged, STATUE).Where(e => e.OtherUnitId == HITTER).ToDictionary(e => e.Tick, e => e.Amount);
        }

        [Test]
        public void HexLastsExactlyItsDurationAndHalvesArmor()
        {
            BattleResult result = HexedStatue(Hitter(100));

            BattleEvent applied = EventsOf(result, BattleEventType.StatusApplied, STATUE).First(e => e.Status == StatusKind.Hex);
            BattleEvent ended = EventsOf(result, BattleEventType.StatusEnded, STATUE).First(e => e.Status == StatusKind.Hex);
            Dictionary<int, int> hits = HitterDamageByTick(result);

            Assert.That(applied.Tick, Is.EqualTo(90));
            Assert.That(applied.Amount, Is.EqualTo(100));
            Assert.That(applied.OtherUnitId, Is.EqualTo(HEXER));
            Assert.That(ended.Tick, Is.EqualTo(190));
            Assert.That(hits[90], Is.EqualTo(100 * 100 / (100 + ARMOR)), "the hit on the tick of the cast lands before the hex");
            Assert.That(hits[110], Is.EqualTo(100 * 100 / (100 + ARMOR / 2)), "41 armor halves to 20 (rounding down)");
            Assert.That(hits[190], Is.EqualTo(100 * 100 / (100 + ARMOR / 2)), "still hexed on the last tick");
            Assert.That(hits[210], Is.EqualTo(100 * 100 / (100 + ARMOR)), "unhexed again until the next hex lands at the end of this tick");
            Assert.That(hits[230], Is.EqualTo(100 * 100 / (100 + ARMOR / 2)));
        }

        [Test]
        public void HexHalvesMagicResistToo()
        {
            BattleResult result = HexedStatue(Hitter(100, DamageType.Magic));

            Dictionary<int, int> hits = HitterDamageByTick(result);

            Assert.That(hits[70], Is.EqualTo(100 * 100 / (100 + MAGIC_RESIST)));
            Assert.That(hits[110], Is.EqualTo(100 * 100 / (100 + MAGIC_RESIST / 2)), "21 magic resist halves to 10");
        }

        [Test]
        public void ACastWhileHexedRefreshesTheHexAndDoesNotStackIt()
        {
            // A cast every 80 ticks (60, 140, 220 and so on) lands before each 100-tick hex runs out: the hex never ends, and armor is halved once, not quartered.
            BattleResult result = HexedStatue(Hitter(100), hexerInterval: 40);

            var casts = EventsOf(result, BattleEventType.StatusApplied, STATUE).Where(e => e.Status == StatusKind.Hex).Select(e => e.Tick).Take(3).ToList();
            Dictionary<int, int> hits = HitterDamageByTick(result);

            Assert.That(casts, Is.EqualTo(new[] { 60, 140, 220 }));
            Assert.That(EventsOf(result, BattleEventType.StatusEnded, STATUE).Where(e => e.Status == StatusKind.Hex && e.Tick < 700), Is.Empty);
            Assert.That(hits[150], Is.EqualTo(100 * 100 / (100 + ARMOR / 2)), "halved once");
            Assert.That(hits[170], Is.EqualTo(100 * 100 / (100 + ARMOR / 2)));
        }

        [Test]
        public void TheCastDoesNoDamage()
        {
            BattleResult result = HexedStatue(Hitter(100));

            Assert.That(EventsOf(result, BattleEventType.Damaged).Where(e => e.OtherUnitId == HEXER && e.Tick == 90), Is.Empty);
        }

        [Test]
        public void AHexedUnitStillMovesAndActs()
        {
            var status = new StatusEffects();
            status.Apply(StatusKind.Hex, 5, 100);

            Assert.That(status.IsHexed(6), Is.True);
            Assert.That(status.CannotAct(6), Is.False);
            Assert.That(status.CanMove(6), Is.True);
            Assert.That(status.IsHexed(105), Is.True);
            Assert.That(status.IsHexed(106), Is.False);
        }

        [Test]
        public void FreezeIsLikeStunAndRootOnlyStopsMoving()
        {
            var status = new StatusEffects();
            status.Apply(StatusKind.Freeze, 0, 30);
            status.Apply(StatusKind.Root, 100, 30);

            Assert.That(status.CannotAct(1), Is.True);
            Assert.That(status.CanMove(30), Is.False);
            Assert.That(status.CannotAct(31), Is.False);
            Assert.That(status.CannotAct(110), Is.False, "a rooted unit still acts");
            Assert.That(status.CanMove(110), Is.False);
            Assert.That(status.EndIfExpired(StatusKind.Freeze, 30), Is.True);
        }

        [Test]
        public void AHexFightPlaysOutTheSameEveryTime()
        {
            uint hash = EventHash.Compute(HexedStatue(Hitter(100)).Events);

            Assert.That(EventHash.Compute(HexedStatue(Hitter(100)).Events), Is.EqualTo(hash));
        }
    }
}
