using System;
using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// Every piece the player owns (in the Armory or worn) as a button to pick, two picks at a time, the first and the
    /// second shown apart; a third pick replaces the second. The blacksmith and Field Forge (prep) build their actions on
    /// it. It only picks; the caller acts on the picks.
    /// </summary>
    public sealed class GearPieceGrid
    {
        /// <summary>What the feedback is told after an action on the picks: copies of the two picks and where they were, and the new piece's button and name.</summary>
        public delegate void PickFeedback(VisualElement firstCopy, Rect firstArea, VisualElement secondCopy, Rect secondArea, VisualElement made, string madeName);

        public const int PICK_COUNT = 2;

        private const string PIECE_CLASS = "blacksmith-piece";
        private const string FIRST_PICK_CLASS = "blacksmith-piece--first";
        private const string SECOND_PICK_CLASS = "blacksmith-piece--second";
        private const string NAME_CLASS = "carve-class-name";

        private readonly VisualElement area;
        private readonly Label emptyText;
        private readonly Action picksChanged;
        private readonly List<GearLocation> picks = new List<GearLocation>(PICK_COUNT);
        private RunState run;
        private UnitCatalogAsset catalog;

        /// <param name="area">Where the piece buttons go (a scroll view's content).</param>
        /// <param name="emptyText">Shown instead when the player owns no piece.</param>
        /// <param name="picksChanged">Called after a press picks or drops a piece.</param>
        public GearPieceGrid(VisualElement area, Label emptyText, Action picksChanged)
        {
            this.area = area;
            this.emptyText = emptyText;
            this.picksChanged = picksChanged;
            area.AddToClassList("blacksmith-piece-grid");
            emptyText.text = GameText.Get("blacksmith.empty");
        }

        public IReadOnlyList<GearLocation> Picks => picks;

        /// <summary>Shows the run's pieces and the picks still there; a new run starts with none picked.</summary>
        public void Show(RunState currentRun, UnitCatalogAsset unitCatalog)
        {
            if (currentRun != run)
            {
                picks.Clear();
            }

            run = currentRun;
            catalog = unitCatalog;
            picks.RemoveAll(location => !run.GearAt(location).HasValue);
            Build();
        }

        public void ClearPicks()
        {
            picks.Clear();
        }

        /// <summary>Whether <paramref name="check"/> lets the two picks through (a missing pick is <see cref="RunResult.InvalidGear"/>).</summary>
        public RunResult Check(Func<GearLocation, GearLocation, RunResult> check)
        {
            return picks.Count < PICK_COUNT ? RunResult.InvalidGear : check(picks[0], picks[1]);
        }

        /// <summary>
        /// Runs a two-piece action on the picks (taken out first, so a redraw on the change shows the grid without them) and
        /// plays its feedback: copies of the two picks from where they were, and the new piece's button. A refusal puts the
        /// picks back, shows the reason and plays <paramref name="refused"/> on what was pressed. Needs two picks.
        /// </summary>
        public RunResult Act(Func<GearLocation, GearLocation, RunResult> action, VisualElement pressed, PickFeedback answer, Toast toast, Action<VisualElement> refused)
        {
            GearLocation first = picks[0];
            GearLocation second = picks[1];
            Rect firstArea = ButtonOf(first)?.worldBound ?? Rect.zero;
            Rect secondArea = ButtonOf(second)?.worldBound ?? Rect.zero;
            VisualElement firstCopy = CopyOf(first);
            VisualElement secondCopy = CopyOf(second);
            picks.Clear();
            RunResult result = action(first, second);
            if (result != RunResult.Ok)
            {
                picks.Add(first);
                picks.Add(second);
                toast.Show(RunMessages.For(result));
                refused(pressed);
                return result;
            }

            Build();
            VisualElement made = ButtonOf(first.AfterRemoving(second));
            answer(firstCopy, firstArea, secondCopy, secondArea, made, NameOn(made));
            return result;
        }

        /// <summary>The button of the piece at a location, as the grid shows it now (null when there is none).</summary>
        private VisualElement ButtonOf(GearLocation location)
        {
            int index = run.GearLocations().IndexOf(location);
            return index >= 0 && index < area.childCount ? area[index] : null;
        }

        /// <summary>The name shown on a piece's button.</summary>
        private static string NameOn(VisualElement button)
        {
            return button?.Q<Label>(className: NAME_CLASS)?.text ?? string.Empty;
        }

        /// <summary>A still copy of a piece's button (its look and name, nothing to press), for the feedback to move.</summary>
        private VisualElement CopyOf(GearLocation location)
        {
            var copy = new VisualElement();
            copy.AddToClassList("carve-class");
            copy.AddToClassList(PIECE_CLASS);
            copy.Add(PieceLabel(NAME_CLASS, NameOn(ButtonOf(location))));
            return copy;
        }

        private void Build()
        {
            area.Clear();
            List<GearLocation> locations = run.GearLocations();
            emptyText.style.display = locations.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            foreach (GearLocation location in locations)
            {
                area.Add(PieceButton(location, run.GearAt(location).Value));
            }
        }

        private Button PieceButton(GearLocation location, OwnedGear piece)
        {
            var button = new Button(() => Pick(location));
            button.AddToClassList("carve-class");
            button.AddToClassList(PIECE_CLASS);
            int pick = picks.IndexOf(location);
            button.EnableInClassList(FIRST_PICK_CLASS, pick == 0);
            button.EnableInClassList(SECOND_PICK_CLASS, pick == 1);

            GearCatalogEntry entry = run.Prep.Gear.Find(piece);
            button.Add(PieceLabel(NAME_CLASS, entry != null ? GameText.Get(entry.Id) : piece.Id));
            button.Add(PieceLabel("blacksmith-piece-tag", entry != null ? GearText.Tag(entry.Kind) : string.Empty));
            button.Add(PieceLabel("blacksmith-piece-place", PlaceOf(location)));
            if (pick >= 0)
            {
                button.Add(PieceLabel("blacksmith-pick-badge", GameText.Get(pick == 0 ? "blacksmith.pick_first" : "blacksmith.pick_second")));
            }

            return button;
        }

        private string PlaceOf(GearLocation location)
        {
            if (!location.IsWorn)
            {
                return GameText.Get("blacksmith.armory");
            }

            OwnedUnit wearer = run.Prep.Roster.Get(location.Unit);
            return GameText.Format("blacksmith.worn_by", GameText.Get(catalog.Get(wearer.Entry.Id).NameKey));
        }

        private static Label PieceLabel(string styleClass, string text)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(styleClass);
            return label;
        }

        private void Pick(GearLocation location)
        {
            if (!picks.Remove(location))
            {
                if (picks.Count == PICK_COUNT)
                {
                    picks.RemoveAt(PICK_COUNT - 1);
                }

                picks.Add(location);
            }

            Build();
            picksChanged?.Invoke();
        }
    }
}
