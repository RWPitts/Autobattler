using NUnit.Framework;
using UnityEngine;

namespace Autobattler.Tests
{
    /// <summary>Checks where the map's hover card goes beside a stop: right by default, flipped left at the right edge, inside the screen.</summary>
    public sealed class PreviewPlacementTests
    {
        private const float GAP = 20f;
        private const float MARGIN = 16f;
        private const float ARROW_INSET = 30f;

        private static readonly Vector2 SCREEN = new Vector2(1920f, 1080f);
        private static readonly Vector2 CARD = new Vector2(390f, 400f);

        private readonly PreviewPlacement placement = new PreviewPlacement(GAP, MARGIN, ARROW_INSET);

        [Test]
        public void ACardGoesOnTheStopsRightCentredOnIt()
        {
            var stop = new Rect(600f, 500f, 72f, 72f);

            PreviewPlace place = placement.Place(stop, CARD, SCREEN);

            Assert.IsFalse(place.IsLeft);
            Assert.AreEqual(stop.xMax + GAP, place.Position.x, 0.01f);
            Assert.AreEqual(stop.center.y - CARD.y / 2f, place.Position.y, 0.01f);
            Assert.AreEqual(CARD.y / 2f, place.ArrowY, 0.01f);
        }

        [Test]
        public void ACardThatWouldCrossTheRightEdgeFlipsToTheLeft()
        {
            var stop = new Rect(1600f, 500f, 72f, 72f);

            PreviewPlace place = placement.Place(stop, CARD, SCREEN);

            Assert.IsTrue(place.IsLeft);
            Assert.AreEqual(stop.xMin - GAP - CARD.x, place.Position.x, 0.01f);
            Assert.LessOrEqual(place.Position.x + CARD.x, stop.xMin);
        }

        [Test]
        public void ACardJustFittingOnTheRightStaysThere()
        {
            float stopRight = SCREEN.x - MARGIN - CARD.x - GAP;
            var stop = new Rect(stopRight - 72f, 500f, 72f, 72f);

            PreviewPlace place = placement.Place(stop, CARD, SCREEN);

            Assert.IsFalse(place.IsLeft);
        }

        [Test]
        public void ACardNearTheTopIsPushedDownAndItsPointerStillFindsTheStop()
        {
            var stop = new Rect(600f, 60f, 72f, 72f);

            PreviewPlace place = placement.Place(stop, CARD, SCREEN);

            Assert.AreEqual(MARGIN, place.Position.y, 0.01f);
            Assert.AreEqual(stop.center.y - MARGIN, place.ArrowY, 0.01f);
        }

        [Test]
        public void ACardNearTheBottomIsPushedUpInsideTheScreen()
        {
            var stop = new Rect(600f, 1000f, 72f, 72f);

            PreviewPlace place = placement.Place(stop, CARD, SCREEN);

            Assert.AreEqual(SCREEN.y - MARGIN - CARD.y, place.Position.y, 0.01f);
            Assert.AreEqual(CARD.y - ARROW_INSET, place.ArrowY, 0.01f);
        }

        [Test]
        public void ThePointerKeepsClearOfTheCardsCorners()
        {
            var stop = new Rect(600f, 0f, 72f, 20f);

            PreviewPlace place = placement.Place(stop, CARD, SCREEN);

            Assert.AreEqual(ARROW_INSET, place.ArrowY, 0.01f);
        }
    }
}
