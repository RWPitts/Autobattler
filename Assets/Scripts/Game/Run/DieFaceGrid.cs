using System;
using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The 18 faces of the Recruit dice as tiles to press, die by die (<see cref="FaceTile"/>). The views that use it (the
    /// Gild picker) decide what a press does and which tiles are greyed or picked.
    /// </summary>
    public sealed class DieFaceGrid
    {
        private const string SELECTED_CLASS = "carve-face--selected";

        private readonly Button[] buttons = new Button[DiceTray.FACE_COUNT];
        private readonly FaceTile[] tiles = new FaceTile[DiceTray.FACE_COUNT];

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
                    buttons[face] = new Button(() => pressed(face));
                    tiles[face] = new FaceTile(buttons[face]);
                    dieElement.Add(buttons[face]);
                }
            }
        }

        /// <summary>The tile of a tray face (0 to 17).</summary>
        public Button Tile(int face)
        {
            return buttons[face];
        }

        /// <summary>Draws a face on the tile of a tray face (0 to 17): what the tray has there, or a face shown in its place.</summary>
        public void Show(int face, DieFace dieFace)
        {
            tiles[face].Show(dieFace);
        }

        /// <summary>Marks the tile of a tray face as picked, or not.</summary>
        public void SetPicked(int face, bool isPicked)
        {
            buttons[face].EnableInClassList(SELECTED_CLASS, isPicked);
        }
    }
}
