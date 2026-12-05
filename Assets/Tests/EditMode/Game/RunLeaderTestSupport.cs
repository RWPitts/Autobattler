using Autobattler.Run;
using NUnit.Framework;

namespace Autobattler.Tests
{
    /// <summary>Gets a new run past its leader pick for tests about something else.</summary>
    internal static class RunLeaderTestSupport
    {
        /// <summary>
        /// Chooses the first offered leader that needs no follow-up (not the Captain or the Banner-Bearer), so the run goes
        /// straight to the map. Of 3 different leaders, at least one is such a leader.
        /// </summary>
        public static RunState ChoosePlainLeader(RunState run)
        {
            for (int i = 0; i < run.LeaderOffers.Count; i++)
            {
                LeaderKind leader = run.LeaderOffers[i];
                if (leader != LeaderKind.Captain && leader != LeaderKind.BannerBearer)
                {
                    Assert.AreEqual(RunResult.Ok, run.ChooseLeader(i));
                    Assert.AreEqual(RunPhase.ChooseStop, run.Phase);
                    return run;
                }
            }

            Assert.Fail("No leader without a follow-up was offered.");
            return run;
        }
    }
}
