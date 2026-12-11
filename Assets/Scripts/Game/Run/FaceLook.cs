using System;
using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// How a Recruit die face looks, as style classes: a Class face shows its class band, a Gilded face its band and a gold
    /// frame, and the other kinds a picture (Wild a star, Gold a coin pile, Gear a crate, Echo a ring, Training a scroll,
    /// Big Training a golden scroll). Faces.uss draws them.
    /// </summary>
    public static class FaceLook
    {
        public const string GILDED_CLASS = "face--gilded";
        private const string ART_CLASS_PREFIX = "face-art--";

        private static readonly FaceKind[] kinds = (FaceKind[])Enum.GetValues(typeof(FaceKind));

        /// <summary>Draws a face on a tile (band and gold frame) and its picture on <paramref name="art"/>; <paramref name="unitClass"/> is the class of a Class or Gilded face, or null.</summary>
        public static void Show(VisualElement tile, VisualElement art, FaceKind kind, UnitClass? unitClass)
        {
            ClassBand.Show(tile, unitClass);
            tile.EnableInClassList(GILDED_CLASS, kind == FaceKind.Gilded);
            ShowArt(art, kind);
        }

        /// <summary>Draws a face of the tray on a tile and its picture.</summary>
        public static void Show(VisualElement tile, VisualElement art, DieFace face)
        {
            Show(tile, art, face.Kind, face.HasClass ? face.Class : (UnitClass?)null);
        }

        /// <summary>Puts a kind's picture on an element (none for Class and Gilded faces, or for null).</summary>
        public static void ShowArt(VisualElement art, FaceKind? kind)
        {
            foreach (FaceKind each in kinds)
            {
                string artClass = ArtClassOf(each);
                if (artClass != null)
                {
                    art.EnableInClassList(artClass, each == kind);
                }
            }
        }

        /// <summary>The style class of a kind's picture, or null for Class and Gilded faces, which show their class band instead.</summary>
        public static string ArtClassOf(FaceKind kind)
        {
            return kind == FaceKind.Class || kind == FaceKind.Gilded ? null : ART_CLASS_PREFIX + kind.ToString().ToLowerInvariant();
        }
    }
}
