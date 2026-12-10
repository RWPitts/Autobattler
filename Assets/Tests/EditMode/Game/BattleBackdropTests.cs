using Autobattler.Run;
using NUnit.Framework;

namespace Autobattler.Tests
{
    /// <summary>Which backdrop the battle scene shows: the fight one for a normal fight, the big-fight one for an elite or the boss, none without a stop.</summary>
    public class BattleBackdropTests
    {
        private const string FIGHT = "fight";
        private const string BIG_FIGHT = "big fight";
        private const string BOSS = "boss";

        [Test]
        public void ANormalFightGetsTheFightBackdrop()
        {
            Assert.AreEqual(FIGHT, BattleBackdrop.Pick(StopType.Fight, FIGHT, BIG_FIGHT));
        }

        [TestCase(StopType.Elite)]
        [TestCase(StopType.Boss)]
        public void AnEliteOrTheBossGetsTheBigFightBackdrop(StopType stop)
        {
            Assert.AreEqual(BIG_FIGHT, BattleBackdrop.Pick(stop, FIGHT, BIG_FIGHT));
        }

        [Test]
        public void DedicatedBossBackdropLeavesTheEliteBackdropInUseForElites()
        {
            Assert.AreEqual(BOSS, BattleBackdrop.Pick(StopType.Boss, FIGHT, BIG_FIGHT, BOSS));
            Assert.AreEqual(BIG_FIGHT, BattleBackdrop.Pick(StopType.Elite, FIGHT, BIG_FIGHT, BOSS));
        }

        [Test]
        public void NoStopGetsNoBackdrop()
        {
            Assert.IsNull(BattleBackdrop.Pick<string>(null, FIGHT, BIG_FIGHT));
        }

        [Test]
        public void AMissingBigFightBackdropLeavesNone()
        {
            Assert.IsNull(BattleBackdrop.Pick<string>(StopType.Boss, FIGHT, null));
        }
    }
}
