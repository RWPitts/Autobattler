using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    /// <summary>Helpers for leader and boon tests: a run that picked a leader, a run or prep with a boon taken.</summary>
    internal static class LeaderBoonTestSupport
    {
        public static readonly RunContent Content = RunTestContent.Create(RunTestPlay.QuietEvent());

        /// <summary>A new run that picked this leader through the leader pick: the first seed that offers it.</summary>
        public static RunState StartWithLeader(LeaderKind leader, RunContent content = null)
        {
            for (int seed = 1; seed < 200; seed++)
            {
                RunState run = RunState.Start(content ?? Content, seed);
                for (int i = 0; i < run.LeaderOffers.Count; i++)
                {
                    if (run.LeaderOffers[i] == leader)
                    {
                        Assert.That(run.ChooseLeader(i), Is.EqualTo(RunResult.Ok));
                        return run;
                    }
                }
            }

            Assert.Fail("No seed offered the " + leader + ".");
            return null;
        }

        /// <summary>A run past its leader pick with no leader and this boon taken.</summary>
        public static RunState StartWithBoon(BoonKind boon, RunContent content = null, int seed = 1)
        {
            RunState run = RunTestPlay.StartWithoutLeader(content ?? Content, seed);
            Take(run.Prep.Bonuses, boon);
            return run;
        }

        /// <summary>A practice prep (no gear) with this boon taken.</summary>
        public static PrepState PrepWithBoon(BoonKind boon)
        {
            PrepState prep = RunTestSupport.NewPrep();
            Take(prep.Bonuses, boon);
            return prep;
        }

        /// <summary>A run at its first boon pick, with Gilded Path the one boon on offer (set through its save).</summary>
        public static RunState AtGildedPathPick()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 1);
            RunTestPlay.GoTo(run, stop => stop.Id.Floor == RunRules.FIRST_BOON_PICK_FLOOR, "floor 3");
            RunTestPlay.LeaveStop(run);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.BoonPick));
            RunSaveData data = run.Save();
            data.boonOffers = new[] { BoonKind.GildedPath };
            return FaceTestSupport.WithEveryClassOnEveryDie(RunState.Load(Content, data), Content);
        }

        /// <summary>Puts Echo faces on every tray face but the first <paramref name="keep"/>, so only those stay plain Class faces.</summary>
        public static void KeepClassFaces(RunState run, int keep)
        {
            for (int face = keep; face < DiceTray.FACE_COUNT; face++)
            {
                FaceTestSupport.SetFace(run.Prep.Dice, face, DieFace.Of(FaceKind.Echo), run.Prep.Act);
            }
        }

        /// <summary>Takes a boon; a picks-2–3 boon comes after Field Forge, as a run's first pick can't offer it.</summary>
        public static void Take(RunBonuses bonuses, BoonKind boon)
        {
            if (!boon.FitsFirstPick() && bonuses.Boons.Count == 0)
            {
                bonuses.AddBoon(BoonKind.FieldForge);
            }

            bonuses.AddBoon(boon);
        }
    }
}
