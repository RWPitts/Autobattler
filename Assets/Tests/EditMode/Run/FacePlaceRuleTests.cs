using NUnit.Framework;
using static Autobattler.Run.Tests.LeaderBoonTestSupport;
using static Autobattler.Run.Tests.RunTestPlay;

namespace Autobattler.Run.Tests
{
    /// <summary>The rules behind the face placer, run against a run: the blacksmith's Gild, a face card's or event's placement, and Gilded Path.</summary>
    public class FacePlaceRuleTests
    {
        private static readonly RunContent Content = RunTestContent.Create(QuietEvent());

        [SetUp]
        public void ReadTheTextFileAgain()
        {
            GameText.Reload();
        }

        private static RunState AtBlacksmith(int gold)
        {
            RunState run = StartWithoutLeader(Content, 1);
            GoTo(run, StopType.Blacksmith);
            run = FaceTestSupport.WithEveryClassOnEveryDie(run, Content);
            run.Prep.SpendGold(run.Prep.Gold);
            run.Prep.AddGold(gold);
            return run;
        }

        /// <summary>At an event whose first choice gives a Gold face, with that choice taken: the Gold face waits to be placed.</summary>
        private static RunState PlacingEventGold()
        {
            EventDefinition shrine = RunTestContent.Event(
                "gold_shrine",
                RunTestContent.Choice("take", EventEffect.Face(FaceKind.Gold)),
                RunTestContent.Choice("leave"));
            RunContent content = RunTestContent.Create(shrine);
            RunState run = StartWithoutLeader(content, 2);
            GoTo(run, StopType.Event);
            run = FaceTestSupport.WithEveryClassOnEveryDie(run, content);
            Assert.That(run.ChooseEvent(0), Is.EqualTo(RunResult.Ok));
            Assert.That(run.PlacingFace, Is.EqualTo(FaceKind.Gold));
            return run;
        }

        [Test]
        public void GildTakesOnlyPlainClassFaces()
        {
            RunState run = AtBlacksmith(RunRules.GILD_COST * 2);
            int act = run.Prep.Act;
            run.Prep.Dice.Place(FaceKind.Gold, 0, act);
            run.Prep.Dice.Place(FaceKind.Wild, 1, act);
            run.Prep.Dice.Place(FaceKind.Gilded, 2, act);
            run.Prep.Dice.Place(FaceKind.Echo, 3, act);
            var rule = new GildFaceRule(run, null);

            Assert.That(rule.Kind, Is.EqualTo(FaceKind.Gilded));
            for (int face = 0; face < 4; face++)
            {
                Assert.That(rule.Check(face), Is.EqualTo(RunResult.InvalidChoice), "face " + face);
            }

            Assert.That(rule.Check(4), Is.EqualTo(RunResult.Ok));
            Assert.That(GildFaceRule.CheckAny(run), Is.EqualTo(RunResult.Ok));
        }

        [Test]
        public void GildPlacesAGildedFaceForItsPriceAndBackReturnsToTheBlacksmith()
        {
            RunState run = AtBlacksmith(RunRules.GILD_COST + 1);
            UnitClass unitClass = run.Prep.Dice.FaceClass(4);
            bool wentBack = false;
            var rule = new GildFaceRule(run, () => wentBack = true);

            Assert.That(rule.Place(4), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Dice.FaceOf(4), Is.EqualTo(DieFace.Of(FaceKind.Gilded, unitClass)));
            Assert.That(run.Prep.Gold, Is.EqualTo(1));
            Assert.That(rule.CanGoBack, Is.True);
            rule.Back();
            Assert.That(wentBack, Is.True);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Blacksmith));
        }

        [Test]
        public void GildSaysWhyNoFaceCanBeGilded()
        {
            RunState broke = AtBlacksmith(RunRules.GILD_COST - 1);
            Assert.That(GildFaceRule.CheckAny(broke), Is.EqualTo(RunResult.NotEnoughGold));

            RunState noClassFace = AtBlacksmith(RunRules.GILD_COST);
            KeepClassFaces(noClassFace, 0);
            Assert.That(GildFaceRule.CheckAny(noClassFace), Is.EqualTo(RunResult.InvalidChoice));
        }

        [Test]
        public void RunPlacementFollowsTheTraysRulesWithTheGoldAndGearLimit()
        {
            RunState run = PlacingEventGold();
            DiceTray dice = run.Prep.Dice;
            for (int face = 0; face < RunRules.GOLD_GEAR_FACES_PER_DIE; face++)
            {
                dice.Place(FaceKind.Gear, face, run.Prep.Act);
            }

            var rule = new RunFacePlaceRule(run);

            Assert.That(rule.Kind, Is.EqualTo(FaceKind.Gold));
            for (int face = 0; face < DiceTray.FACE_COUNT; face++)
            {
                Assert.That(rule.Check(face) == RunResult.Ok, Is.EqualTo(dice.CanPlace(FaceKind.Gold, face)), "face " + face);
            }

            Assert.That(rule.Check(0), Is.EqualTo(RunResult.Ok), "a Gold face may replace a Gear face on a full die");
            Assert.That(rule.Check(RunRules.GOLD_GEAR_FACES_PER_DIE), Is.EqualTo(RunResult.InvalidChoice), "the first die holds its 2 Gold and Gear faces");
            int otherDie = RunRules.DIE_FACES;
            Assert.That(rule.Check(otherDie), Is.EqualTo(RunResult.Ok));

            Assert.That(rule.Place(otherDie), Is.EqualTo(RunResult.Ok));
            Assert.That(dice.FaceOf(otherDie).Kind, Is.EqualTo(FaceKind.Gold));
            Assert.That(run.PlacingFace, Is.Null);
        }

        [Test]
        public void AnEventFaceCanBeBackedOutOf()
        {
            RunState run = PlacingEventGold();
            var rule = new RunFacePlaceRule(run);

            Assert.That(rule.CanGoBack, Is.True);
            Assert.That(rule.Title, Does.Not.StartWith("#"));
            rule.Back();

            Assert.That(run.PlacingFace, Is.Null);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Event));
        }

        [Test]
        public void GildedPathOffersNoBackAndCountsItsFacesInTheTitle()
        {
            RunState run = AtGildedPathPick();
            Assert.That(run.ChooseBoon(0), Is.EqualTo(RunResult.Ok));
            var rule = new RunFacePlaceRule(run);

            Assert.That(rule.Kind, Is.EqualTo(FaceKind.Gilded));
            Assert.That(rule.CanGoBack, Is.False);
            Assert.That(rule.Title, Does.Contain(RunRules.GILDED_PATH_FACES.ToString()));
            Assert.That(rule.Title, Does.Not.StartWith("#"));

            rule.Back();

            Assert.That(run.GildedPathLeft, Is.EqualTo(RunRules.GILDED_PATH_FACES));
            Assert.That(run.PlacingFace, Is.EqualTo(FaceKind.Gilded));
        }
    }
}
