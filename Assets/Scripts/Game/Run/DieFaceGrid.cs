using System;
using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The 18 faces of the Recruit dice as tiles to press, die by die: each tile draws its face by kind (a Class face's
    /// band and class name, a Gilded face's band, gold frame and name, or a special face's picture and name). The views
    /// that use it (a carve, the face placer) decide what a press does and which tiles are greyed or picked.
    /// </summary>
    public sealed class DieFaceGrid
    {
        private const string SELECTED_CLASS = "carve-face--selected";

        private readonly Button[] tiles = new Button[DiceTray.FACE_COUNT];
        private readonly VisualElement[] arts = new VisualElement[DiceTray.FACE_COUNT];
        private readonly Label[] names = new Label[DiceTray.FACE_COUNT];

        /// <param name="diceRow">The row the 3 dice of tiles are built in.</param>
        /// <param name="pressed">Called with the tray face (0 to 17) of a pressed tile.</param>
        public DieFaceGrid(VisualElement diceRow, Action<int> pressed)
        {
            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                var dieElement = new VisualElement();
                dieElement.AddToClassList("carve-die");
                diceRow.Add(dieElement);
                for (int side = 0; side < RunRules.DIE_FACES; side++)
                {
                    int face = die * RunRules.DIE_FACES + side;
                    var tile = new Button(() => pressed(face));
                    tile.AddToClassList("carve-face");
                    tile.Add(Part("class-band"));
                    arts[face] = Part("face-art");
                    tile.Add(arts[face]);
                    names[face] = new Label { pickingMode = PickingMode.Ignore };
                    names[face].AddToClassList("carve-face-name");
                    tile.Add(names[face]);
                    tile.Add(Part("face-frame"));
                    dieElement.Add(tile);
                    tiles[face] = tile;
                }
            }
        }

        /// <summary>The tile of a tray face (0 to 17).</summary>
        public Button Tile(int face)
        {
            return tiles[face];
        }

        /// <summary>Draws a face on the tile of a tray face (0 to 17): what the tray has there, or a face shown in its place.</summary>
        public void Show(int face, DieFace dieFace)
        {
            FaceLook.Show(tiles[face], arts[face], dieFace);
            names[face].text = FaceText.NameOf(dieFace);
        }

        /// <summary>Marks the tile of a tray face as picked, or not.</summary>
        public void SetPicked(int face, bool isPicked)
        {
            tiles[face].EnableInClassList(SELECTED_CLASS, isPicked);
        }

        private static VisualElement Part(string styleClass)
        {
            var part = new VisualElement { pickingMode = PickingMode.Ignore };
            part.AddToClassList(styleClass);
            return part;
        }
    }
}
