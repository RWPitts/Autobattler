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
    /// is a menu layer, so Esc closes it (back to Units &amp; Gear), as does a click on the dimmed map. Hovering a face
    /// (while nothing is dragged) shows its name and what it does when it lands.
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
        private readonly HoverBox hover;
        private readonly VisualElement[] nets = new VisualElement[RunRules.DICE_COUNT];
        private readonly FaceTile[] dieTiles = new FaceTile[DiceTray.FACE_COUNT];
        private readonly List<FaceTile> spareTiles = new List<FaceTile>();
        private readonly FaceDragger dragger;

        /// <param name="screen">The map screen holding the Dice tab's overlay.</param>
        /// <param name="layers">The scene's menu layers: the tab counts as one while it is open.</param>
        /// <param name="run">The run being played, or null.</param>
        /// <param name="effects">The screen's effects layer, where the drags' bursts and flights are drawn.</param>
        /// <param name="hover">The small box that shows a hovered face's name and line.</param>
        public MapDiceTab(VisualElement screen, MenuLayers layers, Func<RunState> run, Toast toast, SoundPlayer sounds, PanelEffects effects, HoverBox hover, DiceTabFeedbackSettings settings)
        {
            this.layers = layers;
            this.run = run;
            this.hover = hover;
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
            var feedback = new DiceTabFeedback(this, effects, sounds, settings);
            dragger = new FaceDragger(overlay, ghost, this, run, toast, sounds, feedback, settings);
            dragger.OnDragStarted += hover.Hide;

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
            hover.Hide();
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

        /// <summary>The tile drawing a spot's face.</summary>
        public VisualElement TileOf(FaceSpot spot)
        {
            return spot.IsSpare ? spareTiles[spot.Index].Element : dieTiles[spot.Index].Element;
        }

        /// <summary>The net drawing a die (0 to 2).</summary>
        public VisualElement NetOf(int die)
        {
            return nets[die];
        }

        /// <summary>Every face the tab draws now: the 18 die faces, then the spare faces.</summary>
        public IEnumerable<FaceSpot> ShownSpots()
        {
            for (int face = 0; face < dieTiles.Length; face++)
            {
                yield return FaceSpot.DieFace(face);
            }

            int spares = run()?.Prep.Dice.SpareFaces.Count ?? 0;
            for (int spare = 0; spare < spares; spare++)
            {
                yield return FaceSpot.Spare(spare);
            }
        }

        /// <summary>The face of the run's dice at a spot.</summary>
        public DieFace FaceAt(FaceSpot spot)
        {
            DiceTray dice = run().Prep.Dice;
            return spot.IsSpare ? dice.SpareFaces[spot.Index] : dice.FaceOf(spot.Index);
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
                nets[die] = net;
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
            TrackHover(dieTiles[face].Element);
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
                TrackHover(tile.Element);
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

        private void TrackHover(VisualElement tile)
        {
            tile.RegisterCallback<PointerEnterEvent>(_ => ShowHoverLine(tile));
            tile.RegisterCallback<PointerLeaveEvent>(_ => hover.Hide());
        }

        /// <summary>The hovered face's name and what it does when it lands: under a die face, over a spare (the spares sit low).</summary>
        private void ShowHoverLine(VisualElement tile)
        {
            RunState current = run();
            if (dragger.IsDragging || current == null || !TryGetSpotOf(tile, out FaceSpot spot))
            {
                return;
            }

            DieFace face = FaceAt(spot);
            string name = FaceText.NameOf(face);
            string line = FaceText.LineOf(face.Kind, current.Prep.Bonuses);
            if (spot.IsSpare)
            {
                hover.ShowAbove(name, line, tile.worldBound);
            }
            else
            {
                hover.ShowBelow(name, line, tile.worldBound);
            }
        }
    }
}
