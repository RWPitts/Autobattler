using System.Collections.Generic;
using Autobattler.Simulation;
using NUnit.Framework;
using static Autobattler.Run.Tests.LeaderBoonTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>When the 3 boon picks open, what they offer, the reroll, and taking a boon.</summary>
    public class BoonPickTests
    {
        [TestCase(0, 2, false, false)]
        [TestCase(0, 3, false, true)]
        [TestCase(1, 6, false, false)]
        [TestCase(1, 4, true, true)]
        [TestCase(1, 7, false, true)]
        [TestCase(2, 9, true, false)]
        [TestCase(2, 10, false, true)]
        [TestCase(3, 13, true, false)]
        public void APickIsDueAfterFloorThreeTheFirstEliteWinOrFloorSevenAndFloorTen(int picksDone, int floorLeft, bool eliteWon, bool due)
        {
            Assert.That(BoonPicks.IsDue(picksDone, floorLeft, eliteWon), Is.EqualTo(due));
        }

        [Test]
        public void TheFirstPickOpensOnLeavingFloorThreeWithThreeAnyPickBoons()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 1);
            RunTestPlay.GoTo(run, stop => stop.Id.Floor == 3, "floor 3");
            Assert.That(run.Prep.Bonuses.Boons, Is.Empty);

            RunTestPlay.LeaveStop(run);

            Assert.That(run.Phase, Is.EqualTo(RunPhase.BoonPick));
            Assert.That(run.BoonOffers.Count, Is.EqualTo(RunRules.BOON_OFFERS));
            Assert.That(run.BoonOffers, Is.Unique);
            foreach (BoonKind boon in run.BoonOffers)
            {
                Assert.That(boon.FitsFirstPick(), Is.True, boon.ToString());
            }
        }

        [Test]
        public void ChoosingABoonTakesItAndGoesBackToChoosingAStop()
        {
            RunState run = AtFirstPick();
            BoonKind offered = run.BoonOffers[2];

            Assert.That(run.ChooseBoon(RunRules.BOON_OFFERS), Is.EqualTo(RunResult.InvalidIndex));
            Assert.That(run.ChooseBoon(2), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Bonuses.Boons, Is.EqualTo(new[] { offered }));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
            Assert.That(run.BoonOffers, Is.Empty);
            Assert.That(run.ChooseBoon(0), Is.EqualTo(RunResult.WrongPhase));
        }

        [Test]
        public void TheFreeRerollOffersThreeNewBoonsOnce()
        {
            RunState run = AtFirstPick();
            var before = new List<BoonKind>(run.BoonOffers);

            Assert.That(run.RerollBoons(), Is.EqualTo(RunResult.Ok));

            Assert.That(run.BoonOffers.Count, Is.EqualTo(RunRules.BOON_OFFERS));
            Assert.That(run.BoonOffers, Is.Unique);
            foreach (BoonKind boon in run.BoonOffers)
            {
                Assert.That(before, Has.No.Member(boon));
                Assert.That(boon.FitsFirstPick(), Is.True);
            }

            Assert.That(run.CanRerollBoons, Is.False);
            Assert.That(run.RerollBoons(), Is.EqualTo(RunResult.RerollUsed));
        }

        [Test]
        public void TheSecondPickOpensAfterTheFirstEliteWinsReward()
        {
            for (int seed = 1; seed <= 50; seed++)
            {
                RunState run = RunTestPlay.StartWithoutLeader(Content, seed);
                if (!HasEliteBefore(run.Map, RunRules.SECOND_BOON_PICK_FLOOR))
                {
                    continue;
                }

                RunTestPlay.GoTo(run, stop => stop.Type == StopType.Elite && stop.Id.Floor < RunRules.SECOND_BOON_PICK_FLOOR, "early elite");
                Assert.That(run.Prep.Bonuses.Boons.Count, Is.EqualTo(1));
                run.ResolveFight(FightOutcome.Win);
                Assert.That(run.Phase, Is.EqualTo(RunPhase.EliteReward));

                run.SkipReward();

                Assert.That(run.Phase, Is.EqualTo(RunPhase.BoonPick));
                return;
            }

            Assert.Fail("No seed had an elite before floor " + RunRules.SECOND_BOON_PICK_FLOOR + ".");
        }

        [Test]
        public void TheSecondPickOpensAfterFloorSevenWhenNoEliteWasWon()
        {
            for (int seed = 1; seed <= 50; seed++)
            {
                RunState run = RunTestPlay.StartWithoutLeader(Content, seed);
                List<StopId> path = PathWithoutElites(run.Map, RunRules.SECOND_BOON_PICK_FLOOR);
                if (path == null)
                {
                    continue;
                }

                for (int i = 0; i < path.Count; i++)
                {
                    Assert.That(run.MoveTo(path[i]), Is.EqualTo(RunResult.Ok));
                    if (i < path.Count - 1)
                    {
                        RunTestPlay.ReturnToMap(run);
                    }
                }

                Assert.That(run.Prep.Bonuses.Boons.Count, Is.EqualTo(1));
                RunTestPlay.LeaveStop(run);

                Assert.That(run.Phase, Is.EqualTo(RunPhase.BoonPick));
                return;
            }

            Assert.Fail("No seed had a path to floor " + RunRules.SECOND_BOON_PICK_FLOOR + " without an elite.");
        }

        [Test]
        public void TheThirdPickOpensAfterFloorTenAndThereAreNoMore()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 1);
            RunTestPlay.GoTo(run, stop => stop.Id.Floor == RunRules.THIRD_BOON_PICK_FLOOR, "floor 10");
            Assert.That(run.Prep.Bonuses.Boons.Count, Is.EqualTo(2));

            RunTestPlay.LeaveStop(run);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.BoonPick));
            run.ChooseBoon(0);

            RunTestPlay.GoTo(run, stop => stop.Id.Floor == RunRules.ACT_FLOORS, "the last floor");
            RunTestPlay.LeaveStop(run);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
            Assert.That(run.Prep.Bonuses.Boons.Count, Is.EqualTo(RunRules.BOON_PICKS));
            Assert.That(run.Prep.Bonuses.Boons, Is.Unique);
        }

        [Test]
        public void PicksTwoAndThreeBoonsNeverShowInTheFirstPick()
        {
            var seen = new HashSet<BoonKind>();
            for (int seed = 1; seed <= 300; seed++)
            {
                foreach (BoonKind boon in BoonPicks.Offer(new RunBonuses(), PlainTray, new SeededRandom(seed), new BoonKind[0]))
                {
                    Assert.That(boon.FitsFirstPick(), Is.True, boon.ToString());
                    seen.Add(boon);
                }
            }

            Assert.That(seen.Count, Is.EqualTo(12), "every first-pick boon but Fortune, which needs a Gold face");
        }

        [Test]
        public void ALaterPickOffersEveryBoonNotTakenAndNeverATakenOne()
        {
            var bonuses = new RunBonuses();
            bonuses.AddBoon(BoonKind.Mentor);
            var seen = new HashSet<BoonKind>();
            for (int seed = 1; seed <= 300; seed++)
            {
                BoonKind[] offer = BoonPicks.Offer(bonuses, PlainTray, new SeededRandom(seed), new BoonKind[0]);
                Assert.That(offer, Is.Unique);
                Assert.That(offer, Has.No.Member(BoonKind.Mentor));
                seen.UnionWith(offer);
            }

            Assert.That(seen.Count, Is.EqualTo(BoonKinds.ALL.Length - 2), "every boon but Mentor and Fortune");
        }

        [Test]
        public void FortuneIsOfferedOnlyWhileADieHoldsAGoldFace()
        {
            PrepState withGold = FaceTestSupport.PrepWithFaces(FaceTestSupport.EveryClassFaces());
            FaceTestSupport.SetFace(withGold.Dice, 0, DieFace.Of(FaceKind.Gold), withGold.Act);
            bool offeredPlain = false;
            bool offeredWithGold = false;
            for (int seed = 1; seed <= 300; seed++)
            {
                offeredPlain |= System.Array.IndexOf(BoonPicks.Offer(new RunBonuses(), PlainTray, new SeededRandom(seed), new BoonKind[0]), BoonKind.Fortune) >= 0;
                offeredWithGold |= System.Array.IndexOf(BoonPicks.Offer(new RunBonuses(), withGold.Dice, new SeededRandom(seed), new BoonKind[0]), BoonKind.Fortune) >= 0;
            }

            Assert.That(offeredPlain, Is.False);
            Assert.That(offeredWithGold, Is.True);
        }

        [Test]
        public void EveryDiceBoonFitsTheFirstPick()
        {
            BoonKind[] diceBoons = { BoonKind.LoadedDice, BoonKind.LuckyPairs, BoonKind.SteadyHand, BoonKind.ExtraRoll, BoonKind.GildedPath, BoonKind.Fortune };
            foreach (BoonKind boon in diceBoons)
            {
                Assert.That(boon.FitsFirstPick(), Is.True, boon.ToString());
            }
        }

        /// <summary>A new tray: Class faces only, so no Gold face for Fortune.</summary>
        /// <summary>A tray of Class faces only, so it has no Gold face.</summary>
        private static readonly DiceTray PlainTray = FaceTestSupport.PrepWithFaces(FaceTestSupport.EveryClassFaces()).Dice;

        private static RunState AtFirstPick()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 1);
            RunTestPlay.GoTo(run, stop => stop.Id.Floor == RunRules.FIRST_BOON_PICK_FLOOR, "floor 3");
            RunTestPlay.LeaveStop(run);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.BoonPick));
            return run;
        }

        private static bool HasEliteBefore(ActMap map, int floor)
        {
            for (int f = 1; f < floor; f++)
            {
                foreach (MapStop stop in map.Floor(f))
                {
                    if (stop.Type == StopType.Elite)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>A path from floor 1 to a stop of <paramref name="floor"/> that meets no elite, or null when there is none.</summary>
        private static List<StopId> PathWithoutElites(ActMap map, int floor)
        {
            foreach (MapStop start in map.Floor(1))
            {
                var path = new List<StopId>();
                if (Walk(map, start, floor, path))
                {
                    return path;
                }
            }

            return null;
        }

        private static bool Walk(ActMap map, MapStop stop, int floor, List<StopId> path)
        {
            if (stop.Type == StopType.Elite)
            {
                return false;
            }

            path.Add(stop.Id);
            if (stop.Id.Floor == floor)
            {
                return true;
            }

            foreach (StopId link in stop.Links)
            {
                if (Walk(map, map.Stop(link), floor, path))
                {
                    return true;
                }
            }

            path.RemoveAt(path.Count - 1);
            return false;
        }
    }
}
