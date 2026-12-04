using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// Draws a piece of gear's picture into a holder element: its one picture, or a combined piece's two pictures side by
    /// side, framed by its kind (a Masterwork piece in gold, an ability piece in purple, a combined piece in teal; USS).
    /// </summary>
    public sealed class GearPictures
    {
        private const string FRAME_CLASS = "gear-picture";
        private const string IMAGE_CLASS = "gear-picture__image";
        private const string NORMAL_CLASS = "gear-kind--normal";
        private const string MASTERWORK_CLASS = "gear-kind--masterwork";
        private const string ABILITY_CLASS = "gear-kind--ability";
        private const string COMBINED_CLASS = "gear-kind--combined";

        private readonly GearCatalogAsset art;
        private readonly GearCatalog catalog;

        /// <param name="art">The catalog asset the pictures come from; null draws empty frames.</param>
        public GearPictures(GearCatalogAsset art, GearCatalog catalog)
        {
            this.art = art;
            this.catalog = catalog;
        }

        /// <summary>The USS class that tints a frame or pip by a piece's kind.</summary>
        public static string KindClass(GearKind kind)
        {
            switch (kind)
            {
                case GearKind.Masterwork:
                    return MASTERWORK_CLASS;
                case GearKind.Ability:
                    return ABILITY_CLASS;
                case GearKind.Combined:
                    return COMBINED_CLASS;
                default:
                    return NORMAL_CLASS;
            }
        }

        public void Show(VisualElement holder, OwnedGear piece)
        {
            Clear(holder);
            holder.AddToClassList(FRAME_CLASS);
            GearKind kind = catalog.Find(piece)?.Kind ?? GearKind.Normal;
            holder.AddToClassList(KindClass(kind));
            AddImage(holder, piece.Id);
            if (piece.IsCombined)
            {
                AddImage(holder, piece.SecondId);
            }
        }

        /// <summary>Takes the picture and its kind's frame off a holder.</summary>
        public void Clear(VisualElement holder)
        {
            holder.Clear();
            holder.RemoveFromClassList(NORMAL_CLASS);
            holder.RemoveFromClassList(MASTERWORK_CLASS);
            holder.RemoveFromClassList(ABILITY_CLASS);
            holder.RemoveFromClassList(COMBINED_CLASS);
        }

        private void AddImage(VisualElement holder, string id)
        {
            var image = new VisualElement { pickingMode = PickingMode.Ignore };
            image.AddToClassList(IMAGE_CLASS);
            Sprite sprite = art != null ? art.PictureOf(id) : null;
            if (sprite != null)
            {
                image.style.backgroundImage = new StyleBackground(sprite);
            }

            holder.Add(image);
        }
    }
}
