using System;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>A piece of gear's picture moving over the prep screen in the effects layer: flying on a bow to its new place, or shrinking away where it was dropped. Positions are panel points.</summary>
    public sealed class GearFlight
    {
        private readonly PanelEffects effects;
        private readonly GearPictures pictures;
        private readonly GearFeedbackSettings settings;

        public GearFlight(PanelEffects effects, GearPictures pictures, GearFeedbackSettings settings)
        {
            this.effects = effects;
            this.pictures = pictures;
            this.settings = settings;
        }

        /// <summary>
        /// Flies the piece's picture from <paramref name="from"/> to wherever <paramref name="to"/> says, asked every
        /// frame (the place may only be laid out after the flight starts), then calls <paramref name="onArrive"/>.
        /// </summary>
        public void Fly(OwnedGear piece, Vector2 from, Func<Vector2> to, Action onArrive)
        {
            VisualElement picture = Picture(piece, from);
            float bow = settings.FlightArcPixels * (UnityEngine.Random.value < 0.5f ? -1f : 1f);
            PanelTween.Run(
                picture,
                settings.FlightSeconds,
                progress =>
                {
                    Vector2 target = to();
                    if (float.IsNaN(target.x) || float.IsNaN(target.y))
                    {
                        target = from;
                    }

                    Vector2 line = target - from;
                    Vector2 sideways = new Vector2(-line.y, line.x).normalized * (bow * Mathf.Sin(progress * Mathf.PI));
                    Place(picture, Vector2.Lerp(from, target, Easing.OutCubic(progress)) + sideways);
                },
                () =>
                {
                    effects.Discard(picture);
                    onArrive?.Invoke();
                });
        }

        /// <summary>The piece's picture shrinks to nothing and fades at <paramref name="at"/>.</summary>
        public void Shrink(OwnedGear piece, Vector2 at)
        {
            VisualElement picture = Picture(piece, at);
            PanelTween.Run(
                picture,
                settings.SellShrinkSeconds,
                progress =>
                {
                    picture.style.scale = new Scale(Vector3.one * (1f - Easing.InQuad(progress)));
                    picture.style.opacity = 1f - progress;
                },
                () => effects.Discard(picture));
        }

        private VisualElement Picture(OwnedGear piece, Vector2 center)
        {
            var picture = new VisualElement();
            pictures.Show(picture, piece);
            picture.style.width = settings.PictureSize;
            picture.style.height = settings.PictureSize;
            effects.Adopt(picture);
            Place(picture, center);
            return picture;
        }

        private void Place(VisualElement picture, Vector2 center)
        {
            picture.style.left = center.x - settings.PictureSize * 0.5f;
            picture.style.top = center.y - settings.PictureSize * 0.5f;
        }
    }
}
