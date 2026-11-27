using UnityEngine;

namespace Autobattler
{
    /// <summary>Where the hover card goes and where its pointer points: on the stop's right, or its left when the right has no room.</summary>
    public readonly struct PreviewPlace
    {
        public PreviewPlace(Vector2 position, bool isLeft, float arrowY)
        {
            Position = position;
            IsLeft = isLeft;
            ArrowY = arrowY;
        }

        /// <summary>The card's top-left corner on the screen.</summary>
        public Vector2 Position { get; }

        /// <summary>Whether the card sits on the stop's left (its pointer then is on the card's right edge).</summary>
        public bool IsLeft { get; }

        /// <summary>The height of the pointer's tip from the card's top.</summary>
        public float ArrowY { get; }
    }

    /// <summary>
    /// Places the hover card beside a stop: a gap to its right, flipped to its left when it would cross the screen's right
    /// edge, centred on the stop's height and kept inside the screen top to bottom. The pointer follows the stop.
    /// </summary>
    public sealed class PreviewPlacement
    {
        private readonly float gap;
        private readonly float margin;
        private readonly float arrowInset;

        /// <param name="gap">Pixels between the stop's box and the card.</param>
        /// <param name="margin">Pixels the card keeps from the screen's edges.</param>
        /// <param name="arrowInset">Pixels the pointer's tip keeps from the card's top and bottom.</param>
        public PreviewPlacement(float gap, float margin, float arrowInset)
        {
            this.gap = gap;
            this.margin = margin;
            this.arrowInset = arrowInset;
        }

        public PreviewPlace Place(Rect stop, Vector2 cardSize, Vector2 screenSize)
        {
            float x = stop.xMax + gap;
            bool isLeft = x + cardSize.x > screenSize.x - margin;
            if (isLeft)
            {
                x = stop.xMin - gap - cardSize.x;
            }

            float lowest = Mathf.Max(margin, screenSize.y - margin - cardSize.y);
            float y = Mathf.Clamp(stop.center.y - cardSize.y / 2f, margin, lowest);
            float arrowY = Mathf.Clamp(stop.center.y - y, arrowInset, Mathf.Max(arrowInset, cardSize.y - arrowInset));
            return new PreviewPlace(new Vector2(x, y), isLeft, arrowY);
        }
    }
}
