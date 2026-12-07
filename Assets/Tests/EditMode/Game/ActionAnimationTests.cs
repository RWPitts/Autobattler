using Autobattler.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Autobattler.Tests
{
    /// <summary>
    /// Checks how the playback clock maps onto an attack or cast clip (its hit moment lands on the event), how one
    /// unit's actions follow each other without flashing idle, and how a shot looks: a bow unit's own arrow or the team-coloured dot.
    /// </summary>
    public class ActionAnimationTests
    {
        // The heroes' Attack clip: 1.833 s long, with its release or blow at 1.0 s.
        private const float CLIP_HIT = 1f;
        private const float CLIP_LENGTH = 1.833f;
        private const float LEAD = 0.3f;
        private const float FOLLOW = 0.3f;
        private const float HIT_TIME = 5f;
        private const float START = HIT_TIME - LEAD;
        private const float TOLERANCE = 0.001f;

        [Test]
        public void BeforeTheLeadTheClipIsNotShown()
        {
            Assert.AreEqual(ActionClipTime.OUTSIDE, ActionClipTime.At(START - 0.05f, START, HIT_TIME, FOLLOW, CLIP_HIT, CLIP_LENGTH));
        }

        [Test]
        public void TheLeadRunsTheClipFromItsStartToItsHitMoment()
        {
            Assert.AreEqual(0f, ActionClipTime.At(START, START, HIT_TIME, FOLLOW, CLIP_HIT, CLIP_LENGTH), TOLERANCE);
            Assert.AreEqual(CLIP_HIT * 0.5f, ActionClipTime.At(START + LEAD * 0.5f, START, HIT_TIME, FOLLOW, CLIP_HIT, CLIP_LENGTH), TOLERANCE);
        }

        [Test]
        public void TheEventShowsTheClipsHitMoment()
        {
            Assert.AreEqual(CLIP_HIT, ActionClipTime.At(HIT_TIME, START, HIT_TIME, FOLLOW, CLIP_HIT, CLIP_LENGTH), TOLERANCE);
        }

        [Test]
        public void TheFollowThroughRunsTheRestOfTheClip()
        {
            float halfway = (CLIP_HIT + CLIP_LENGTH) * 0.5f;
            Assert.AreEqual(halfway, ActionClipTime.At(HIT_TIME + FOLLOW * 0.5f, START, HIT_TIME, FOLLOW, CLIP_HIT, CLIP_LENGTH), TOLERANCE);

            float last = ActionClipTime.At(HIT_TIME + FOLLOW * 0.999f, START, HIT_TIME, FOLLOW, CLIP_HIT, CLIP_LENGTH);
            Assert.That(last, Is.LessThan(CLIP_LENGTH), "The last pose must stay short of the end, where the looping clip wraps.");
            Assert.That(last, Is.GreaterThan(CLIP_LENGTH - 0.01f));
        }

        [Test]
        public void AfterTheFollowThroughTheClipIsNotShown()
        {
            Assert.AreEqual(ActionClipTime.OUTSIDE, ActionClipTime.At(HIT_TIME + FOLLOW + 0.05f, START, HIT_TIME, FOLLOW, CLIP_HIT, CLIP_LENGTH));
        }

        [Test]
        public void AHitRightAfterTheFightStartsHasItsLeadClampedAndRunsTheClipFaster()
        {
            const float earlyHit = 0.1f;
            float start = ActionClipTime.StartTime(earlyHit, LEAD);
            Assert.AreEqual(0f, start);
            Assert.AreEqual(CLIP_HIT * 0.5f, ActionClipTime.At(0.05f, start, earlyHit, FOLLOW, CLIP_HIT, CLIP_LENGTH), TOLERANCE);
            Assert.AreEqual(CLIP_HIT, ActionClipTime.At(earlyHit, start, earlyHit, FOLLOW, CLIP_HIT, CLIP_LENGTH), TOLERANCE);
        }

        [Test]
        public void AHitAtTheFightsFirstMomentShowsTheHitMomentAtOnce()
        {
            Assert.AreEqual(CLIP_HIT, ActionClipTime.At(0f, 0f, 0f, FOLLOW, CLIP_HIT, CLIP_LENGTH), TOLERANCE);
        }

        [Test]
        public void ALaterHitOpensItsWindowOneLeadEarlier()
        {
            Assert.AreEqual(START, ActionClipTime.StartTime(HIT_TIME, LEAD), TOLERANCE);
        }

        [Test]
        public void AShooterWithItsOwnArrowFliesItUntintedAtItsOwnScale()
        {
            Sprite arrow = MakeSprite();
            Sprite dot = MakeSprite();
            var arrowScale = new Vector3(0.4f, 0.4f, 1f);

            ShotLook look = ShotLook.For(arrow, arrowScale, Color.red, dot, 0.25f);

            Assert.AreSame(arrow, look.Sprite);
            Assert.AreEqual(Color.white, look.Color);
            Assert.AreEqual(arrowScale, look.Scale);
            Assert.IsTrue(look.PointsAlongFlight);
        }

        [Test]
        public void AShooterWithoutItsOwnArrowFliesTheTeamColouredDot()
        {
            Sprite dot = MakeSprite();

            ShotLook look = ShotLook.For(null, Vector3.one, Color.red, dot, 0.25f);

            Assert.AreSame(dot, look.Sprite);
            Assert.AreEqual(Color.red, look.Color);
            Assert.AreEqual(new Vector3(0.25f, 0.25f, 1f), look.Scale);
            Assert.IsFalse(look.PointsAlongFlight);
        }

        [Test]
        public void AnArrowPointsAtItsTargetEitherWay()
        {
            Quaternion right = ShotLook.RotationAlong(Vector3.zero, new Vector3(3f, 0f, 0f), out bool rightFlipped);
            Assert.AreEqual(0f, Quaternion.Angle(right, Quaternion.identity), 0.01f);
            Assert.IsFalse(rightFlipped);

            Quaternion left = ShotLook.RotationAlong(Vector3.zero, new Vector3(-3f, 0f, 0f), out bool leftFlipped);
            Assert.AreEqual(Vector3.left.x, (left * Vector3.right).x, 0.001f, "A mirrored (enemy-side) archer's arrow still points at its target.");
            Assert.IsTrue(leftFlipped, "A leftward arrow is flipped so it is not drawn upside down.");

            Quaternion upRight = ShotLook.RotationAlong(Vector3.zero, new Vector3(1f, 1f, 0f), out _);
            Assert.AreEqual(45f, upRight.eulerAngles.z, 0.01f);
        }

        [Test]
        public void AFollowThroughOfZeroEndsTheClipAtTheHit()
        {
            Assert.AreEqual(ActionClipTime.OUTSIDE, ActionClipTime.At(HIT_TIME + 0.01f, START, HIT_TIME, 0f, CLIP_HIT, CLIP_LENGTH));
        }

        [Test]
        public void AWindowOpensOneLeadBeforeItsHitButNotBeforeThePreviousHit()
        {
            // Ticks are 1/20 s: hits at 2.0 s and 2.2 s, with a 0.3 s lead.
            var events = new[] { BattleEvent.Attacked(40, 0, 1), BattleEvent.Attacked(44, 0, 1) };

            var windows = ActionWindow.ListFor(events, 0, LEAD, true);

            Assert.AreEqual(2, windows.Count);
            Assert.AreEqual(1.7f, windows[0].Start, TOLERANCE);
            Assert.AreEqual(2f, windows[1].Start, TOLERANCE, "A very fast attacker's next window waits for its previous release.");
            Assert.AreEqual(2.2f, windows[1].Hit, TOLERANCE);
        }

        [Test]
        public void AWindowListKeepsOnlyItsOwnUnitAndLeavesCastsOutWithoutASkillClip()
        {
            var events = new[] { BattleEvent.Attacked(40, 0, 1), BattleEvent.Attacked(42, 1, 0), BattleEvent.Cast(60, 0, 1) };

            Assert.AreEqual(1, ActionWindow.ListFor(events, 0, LEAD, false).Count);
            var withCasts = ActionWindow.ListFor(events, 0, LEAD, true);
            Assert.AreEqual(2, withCasts.Count);
            Assert.IsTrue(withCasts[1].IsCast);
        }

        [Test]
        public void ASecondActionOnTheSameTickReplacesTheFirst()
        {
            var events = new[] { BattleEvent.Attacked(40, 0, 1), BattleEvent.Cast(40, 0, 2) };

            var windows = ActionWindow.ListFor(events, 0, LEAD, true);

            Assert.AreEqual(1, windows.Count);
            Assert.IsTrue(windows[0].IsCast);
            Assert.AreEqual(1.7f, windows[0].Start, TOLERANCE);
            Assert.AreEqual(2, windows[0].TargetId, "The unit turns toward the later action's target.");
        }

        [Test]
        public void EachWindowRemembersTheUnitItIsAimedAt()
        {
            var events = new[] { BattleEvent.Attacked(40, 0, 1), BattleEvent.Attacked(80, 0, 3) };

            var windows = ActionWindow.ListFor(events, 0, LEAD, true);

            Assert.AreEqual(1, windows[0].TargetId);
            Assert.AreEqual(3, windows[1].TargetId);
        }

        [Test]
        public void AUnitTurnsTowardATargetOnEitherSide()
        {
            Assert.AreEqual(-1f, UnitFacing.Toward(2f, -1f, 1f), "A right-facing unit turns to a target behind it.");
            Assert.AreEqual(1f, UnitFacing.Toward(2f, 4f, -1f), "A left-facing unit turns to a target behind it.");
            Assert.AreEqual(1f, UnitFacing.Toward(2f, 3f, 1f));
        }

        [Test]
        public void AUnitKeepsItsFacingForATargetStraightAboveOrBelow()
        {
            Assert.AreEqual(-1f, UnitFacing.Toward(2f, 2f, -1f));
            Assert.AreEqual(1f, UnitFacing.Toward(2f, 2f + UnitFacing.SIDEWAYS_DEAD_ZONE * 0.5f, 1f));
            Assert.AreEqual(-1f, UnitFacing.Toward(2f, 2f + UnitFacing.SIDEWAYS_DEAD_ZONE * 0.5f, -1f), "A slightly-off target does not flip it.");
        }

        [Test]
        public void BackToBackAttacksEndTheClipAsTheNextStartsAndNeverFlashIdle()
        {
            // Hits 0.55 s apart (a hasted attacker): the second window opens 0.25 s after the first hit, before the 0.3 s follow-through ends.
            ActionTrack track = TrackOf(new ActionWindow(false, 0.7f, 1f), new ActionWindow(false, 1.25f, 1.55f));
            ClipTiming attack = AttackClip();

            float justBeforeNext = track.ClipTimeAt(1.2499f, attack, default, FOLLOW, 0.2f, out _);
            Assert.That(justBeforeNext, Is.GreaterThan(CLIP_LENGTH - 0.01f), "The shortened follow-through reaches the clip's end as the next attack starts.");
            Assert.AreEqual(0f, track.ClipTimeAt(1.25f, attack, default, FOLLOW, 0.2f, out _), TOLERANCE);

            for (float now = 0.7f; now <= 1.85f; now += 0.01f)
            {
                Assert.AreNotEqual(ActionClipTime.OUTSIDE, track.ClipTimeAt(now, attack, default, FOLLOW, 0.2f, out _), "at " + now);
            }
        }

        [Test]
        public void AShortGapHoldsTheLastPoseAndALongGapReturnsToIdle()
        {
            ClipTiming attack = AttackClip();
            // Hits 0.7 s apart: the follow-through ends at 1.3 s, the next window opens at 1.4 s.
            ActionTrack close = TrackOf(new ActionWindow(false, 0.7f, 1f), new ActionWindow(false, 1.4f, 1.7f));
            Assert.AreEqual(ActionClipTime.LastTime(CLIP_HIT, CLIP_LENGTH), close.ClipTimeAt(1.35f, attack, default, FOLLOW, 0.2f, out _), TOLERANCE);

            // Hits 1.5 s apart: the 0.9 s gap goes back to idle.
            ActionTrack far = TrackOf(new ActionWindow(false, 0.7f, 1f), new ActionWindow(false, 2.2f, 2.5f));
            Assert.AreEqual(ActionClipTime.OUTSIDE, far.ClipTimeAt(1.5f, attack, default, FOLLOW, 0.2f, out _));
        }

        [Test]
        public void ACastWindowPlaysTheSkillClip()
        {
            var skill = new ClipTiming(2, 1.167f, 0.867f);
            ActionTrack track = TrackOf(new ActionWindow(true, 0.7f, 1f));

            Assert.AreEqual(0.867f, track.ClipTimeAt(1f, AttackClip(), skill, FOLLOW, 0.2f, out ClipTiming clip), TOLERANCE);
            Assert.AreEqual(skill.StateId, clip.StateId);
        }

        private static ClipTiming AttackClip()
        {
            return new ClipTiming(1, CLIP_LENGTH, CLIP_HIT);
        }

        private static ActionTrack TrackOf(params ActionWindow[] windows)
        {
            var track = new ActionTrack();
            track.Set(windows);
            return track;
        }

        private static Sprite MakeSprite()
        {
            var texture = new Texture2D(4, 4);
            return Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
        }
    }
}
