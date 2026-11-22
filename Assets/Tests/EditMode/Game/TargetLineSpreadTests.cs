using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Autobattler.Tests
{
    /// <summary>Lines that share a column must run side by side instead of lying on top of each other.</summary>
    public class TargetLineSpreadTests
    {
        private const float SIDE = 14f;
        private const float STEP = 12f;

        // Panel points of the cells of column 3 (rows 0 to 3 from the bottom up; y grows downwards on screen).
        private static readonly Vector2 ROW_0 = new Vector2(960f, 702f);
        private static readonly Vector2 ROW_1 = new Vector2(960f, 594f);
        private static readonly Vector2 ROW_2 = new Vector2(960f, 486f);
        private static readonly Vector2 ROW_3 = new Vector2(960f, 378f);

        private static float[] OffsetsOf(params (Vector2 start, Vector2 end)[] lines)
        {
            return TargetLineSpread.Offsets(new List<(Vector2 start, Vector2 end)>(lines), SIDE, STEP);
        }

        private static Vector2 ShiftedStart((Vector2 start, Vector2 end) line, float offset)
        {
            Vector2 direction = (line.end - line.start).normalized;
            return line.start + TargetLineSpread.LeftOf(direction) * offset;
        }

        [Test]
        public void LeftOfAnUpwardLineIsTheScreensLeft()
        {
            Assert.That(TargetLineSpread.LeftOf(Vector2.down), Is.EqualTo(Vector2.left), "screen y points down, so (0,-1) points up the screen");
            Assert.That(TargetLineSpread.LeftOf(Vector2.up), Is.EqualTo(Vector2.right), "a line pointing down the screen has the screen's right on its left");
            Assert.That(TargetLineSpread.LeftOf(Vector2.right), Is.EqualTo(Vector2.down));
        }

        [Test]
        public void ALoneLineIsShiftedByTheSideOffset()
        {
            Assert.That(OffsetsOf((ROW_1, ROW_3)), Is.EqualTo(new[] { SIDE }));
        }

        [Test]
        public void YourLineAndTheEnemysInOneColumnRunSideBySide()
        {
            (Vector2 start, Vector2 end) yours = (ROW_1, ROW_3);
            (Vector2 start, Vector2 end) theirs = (ROW_3, ROW_1);

            float[] offsets = OffsetsOf(yours, theirs);

            Assert.That(offsets, Is.EqualTo(new[] { SIDE, SIDE }), "opposite lines do not pile up, they part by the side rule alone");
            Assert.That(ShiftedStart(yours, offsets[0]).x, Is.EqualTo(960f - SIDE), "your line, pointing up the screen, sits left of the middle");
            Assert.That(ShiftedStart(theirs, offsets[1]).x, Is.EqualTo(960f + SIDE), "the enemy's line, pointing down, sits right of the middle");
        }

        [Test]
        public void TwoLinesOfOneDirectionOnTheSameStretchTakeSeparateSteps()
        {
            float[] offsets = OffsetsOf((ROW_0, ROW_3), (ROW_1, ROW_3));

            Assert.That(offsets, Is.EqualTo(new[] { SIDE, SIDE + STEP }));
        }

        [Test]
        public void ThreeLinesOnOneStretchTakeThreeSteps()
        {
            float[] offsets = OffsetsOf((ROW_0, ROW_3), (ROW_1, ROW_3), (ROW_2, ROW_3));

            Assert.That(offsets, Is.EqualTo(new[] { SIDE, SIDE + STEP, SIDE + 2 * STEP }));
        }

        [Test]
        public void ALineTakesTheLowestStepNoLineItOverlapsHasTaken()
        {
            // The first two overlap each other; the third overlaps only the second one, so it can use the first one's step.
            float[] offsets = OffsetsOf((ROW_0, ROW_2), (ROW_1, ROW_3), (new Vector2(960f, 450f), new Vector2(960f, 300f)));

            Assert.That(offsets[0], Is.EqualTo(SIDE));
            Assert.That(offsets[1], Is.EqualTo(SIDE + STEP));
            Assert.That(offsets[2], Is.EqualTo(SIDE), "it starts past the end of the first line, so only the second line is in its way");
        }

        [Test]
        public void LinesOnTheSameStraightLineThatDoNotMeetDoNotStack()
        {
            float[] offsets = OffsetsOf((ROW_0, ROW_1), (ROW_2, ROW_3));

            Assert.That(offsets, Is.EqualTo(new[] { SIDE, SIDE }));
        }

        [Test]
        public void ParallelLinesInDifferentColumnsDoNotStack()
        {
            float[] offsets = OffsetsOf((ROW_0, ROW_3), (new Vector2(852f, 702f), new Vector2(852f, 378f)));

            Assert.That(offsets, Is.EqualTo(new[] { SIDE, SIDE }));
        }

        [Test]
        public void LinesFromOneCellInDifferentDirectionsDoNotStack()
        {
            float[] offsets = OffsetsOf((ROW_1, ROW_3), (ROW_1, new Vector2(1176f, 378f)));

            Assert.That(offsets, Is.EqualTo(new[] { SIDE, SIDE }));
        }

        [Test]
        public void AZeroLengthLineIsIgnored()
        {
            float[] offsets = OffsetsOf((ROW_1, ROW_1), (ROW_0, ROW_3));

            Assert.That(offsets, Is.EqualTo(new[] { SIDE, SIDE }));
        }

        [Test]
        public void NoLinesMeansNoOffsets()
        {
            Assert.That(OffsetsOf(), Is.Empty);
        }
    }
}
