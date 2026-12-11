using System;
using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The party menu's Dice tab on the map (GDD "Spare faces and the Dice tab"): it dims the map and shows the 3 dice as
    /// unfolded die nets and the spare faces below them, whose faces are dragged to swap (<see cref="FaceDragger"/>). It
    /// is a menu layer, so Esc closes it (back to Units &amp; Gear), as does a click on the dimmed map.
    /// </summary>
    public sealed class MapDiceTab : IMenuLayer
    {
        /// <summary>Which of a die's faces (0 to 5) each cell of its net shows, row by row; -1 is an empty cell. A cross: one row of 4 faces with one face above and one below the second.</summary>
        private static readonly int[][] NET_ROWS =
        {
            new[] { -1, 0 },
            new[] { 1, 2, 3, 4 },
            new[] { -1, 5 },
        };

        private readonly VisualElement overlay;
        private readonly VisualElement spareRow;
        private readonly Label emptyLine;
        private readonly MenuLayers layers;
        private readonly Func<RunState> run;
        private readonly FaceTile[] dieTiles = new FaceTile[DiceTray.FACE_COUNT];
        private readonly List<FaceTile> spareTiles = new List<FaceTile>();
        private readonly FaceDragger dragger;

        /// <param name="screen">The map screen holding the Dice tab's overlay.</param>
        /// <param name="layers">The scene's menu layers: the tab counts as one while it is open.</param>
        /// <param name="run">The run being played, or null.</param>
        public MapDiceTab(VisualElement screen, MenuLayers layers, Func<RunState> run, Toast toast, SoundPlayer sounds)
        {
            this.layers = layers;
            this.run = run;
            overlay = screen.Q("dice-tab");
            spareRow = overlay.Q("dice-tab-spares");
            emptyLine = overlay.Q<Label>("dice-tab-empty");
            overlay.Q<Label>("dice-tab-hint").text = GameText.Get("dice_tab.hint");
            overlay.Q<Label>("dice-tab-spares-title").text = GameText.Get("dice_tab.spares");
            emptyLine.text = GameText.Get("dice_tab.empty");
            BuildNets(overlay.Q("dice-tab-dice"));

            var ghost = new FaceTile(new VisualElement { pickingMode = PickingMode.Ignore });
            ghost.Element.AddToClassList("face-ghost");
            overlay.Add(ghost.Element);
            dragger = new FaceDragger(overlay, ghost, this, run, toast, sounds);

            overlay.RegisterCallback<PointerDownEvent>(OnOverlayPressed);
        }

        /// <summary>Raised when the tab closes (Esc, the dimmed map, the Units &amp; Gear tab, or the map moving on).</summary>
        public event Action OnClosed;

        public bool IsOpen => overlay.style.display == DisplayStyle.Flex;

        public void Open()
        {
            overlay.style.display = DisplayStyle.Flex;
            layers.Opened(this);
            Refresh();
        }

        /// <summary>Closes the tab, letting go of a face being dragged. Closing a closed tab does nothing.</summary>
        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            dragger.Cancel();
            overlay.style.display = DisplayStyle.None;
            layers.Closed(this);
            OnClosed?.Invoke();
        }

        /// <summary>Draws the dice and the spare faces again.</summary>
        public void Refresh()
        {
            RunState current = run();
            if (!IsOpen || current == null)
            {
                return;
            }

            DiceTray dice = current.Prep.Dice;
            for (int face = 0; face < DiceTray.FACE_COUNT; face++)
            {
                dieTiles[face].Show(dice.FaceOf(face));
            }

            ShowSpares(dice.SpareFaces);
        }

        /// <summary>The face drawn at a panel point, if any.</summary>
        public bool TryGetSpotAt(Vector2 point, out FaceSpot spot)
        {
            for (int face = 0; face < dieTiles.Length; face++)
            {
                if (dieTiles[face].Element.worldBound.Contains(point))
                {
                    spot = FaceSpot.DieFace(face);
                    return true;
                }
            }

            for (int spare = 0; spare < spareTiles.Count; spare++)
            {
                if (spareTiles[spare].Element.style.display != DisplayStyle.None && spareTiles[spare].Element.worldBound.Contains(point))
                {
                    spot = FaceSpot.Spare(spare);
                    return true;
                }
            }

            spot = default;
            return false;
        }

        /// <summary>The spot a pressed element belongs to: the tile itself or one of its parts.</summary>
        public static bool TryGetSpotOf(VisualElement element, out FaceSpot spot)
        {
            for (VisualElement current = element; current != null; current = current.parent)
            {
                if (current.userData is FaceSpot found)
                {
                    spot = found;
                    return true;
                }
            }

            spot = default;
            return false;
        }

        void IMenuLayer.Close()
        {
            Close();
        }

        private void OnOverlayPressed(PointerDownEvent evt)
        {
            if (evt.target == overlay && evt.button == 0)
            {
                Close();
            }
        }

        private void BuildNets(VisualElement diceRow)
        {
            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                var net = new VisualElement();
                net.AddToClassList("dice-net");
                diceRow.Add(net);
                foreach (int[] cells in NET_ROWS)
                {
                    var row = new VisualElement { pickingMode = PickingMode.Ignore };
                    row.AddToClassList("dice-net__row");
                    net.Add(row);
                    foreach (int side in cells)
                    {
                        row.Add(side < 0 ? Gap() : DieTile(die * RunRules.DIE_FACES + side).Element);
                    }
                }
            }
        }

        private FaceTile DieTile(int face)
        {
            dieTiles[face] = new FaceTile(new VisualElement { userData = FaceSpot.DieFace(face) });
            return dieTiles[face];
        }

        private static VisualElement Gap()
        {
            var gap = new VisualElement { pickingMode = PickingMode.Ignore };
            gap.AddToClassList("dice-net__gap");
            return gap;
        }

        private void ShowSpares(IReadOnlyList<DieFace> spares)
        {
            while (spareTiles.Count < spares.Count)
            {
                var tile = new FaceTile(new VisualElement { userData = FaceSpot.Spare(spareTiles.Count) });
                spareRow.Add(tile.Element);
                spareTiles.Add(tile);
            }

            for (int spare = 0; spare < spareTiles.Count; spare++)
            {
                bool isShown = spare < spares.Count;
                spareTiles[spare].Element.style.display = isShown ? DisplayStyle.Flex : DisplayStyle.None;
                if (isShown)
                {
                    spareTiles[spare].Show(spares[spare]);
                }
            }

            emptyLine.style.display = spares.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
