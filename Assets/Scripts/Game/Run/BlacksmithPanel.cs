using System;
using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The panel of a blacksmith: every piece the player owns (in the Armory or worn) as a button to pick, two picks at a
    /// time; Combine (two normal pieces, for gold) or Sacrifice (any two, free) makes a new piece in the first pick's place.
    /// A button that would be refused is greyed, and pressing it says why. Your army is under the pieces, then Leave.
    /// </summary>
    public sealed class BlacksmithPanel
    {
        /// <summary>What the feedback is told after Combine or Sacrifice: copies of the two picks and where they were, and the new piece's button and name.</summary>
        private delegate void ForgeFeedback(VisualElement firstCopy, Rect firstArea, VisualElement secondCopy, Rect secondArea, VisualElement made, string madeName);

        private const int PICK_COUNT = 2;
        private const string PIECE_CLASS = "blacksmith-piece";
        private const string FIRST_PICK_CLASS = "blacksmith-piece--first";
        private const string SECOND_PICK_CLASS = "blacksmith-piece--second";
        private const string REFUSED_CLASS = "blacksmith-action--refused";
        private const string NAME_CLASS = "carve-class-name";

        private readonly VisualElement panel;
        private readonly VisualElement pieceArea;
        private readonly Label emptyText;
        private readonly Button combine;
        private readonly Button sacrifice;
        private readonly ArmyStrip army;
        private readonly Toast toast;
        private readonly StopFeedback feedback;
        private readonly Color tint;
        private readonly List<GearLocation> picks = new List<GearLocation>(PICK_COUNT);
        private RunState run;
        private UnitCatalogAsset catalog;

        public BlacksmithPanel(VisualElement root, Toast toast, StopFeedback feedback, Color tint)
        {
            panel = root.Q("blacksmith-panel");
            panel.Q<Label>("blacksmith-title").text = GameText.Get("blacksmith.title");
            panel.Q<Label>("blacksmith-subtitle").text = GameText.Get("blacksmith.subtitle");
            pieceArea = panel.Q<ScrollView>("blacksmith-pieces").contentContainer;
            pieceArea.AddToClassList("blacksmith-piece-grid");
            emptyText = panel.Q<Label>("blacksmith-empty");
            emptyText.text = GameText.Get("blacksmith.empty");
            combine = panel.Q<Button>("blacksmith-combine");
            combine.text = GameText.Format("blacksmith.combine", RunRules.COMBINE_COST);
            combine.clicked += Combine;
            sacrifice = panel.Q<Button>("blacksmith-sacrifice");
            sacrifice.text = GameText.Get("blacksmith.sacrifice");
            sacrifice.clicked += Sacrifice;
            var leave = panel.Q<Button>("blacksmith-leave");
            leave.text = GameText.Get("blacksmith.leave");
            leave.clicked += Leave;
            army = new ArmyStrip(panel.Q("army-strip"), panel.Q<Label>("army-title"));
            this.toast = toast;
            this.feedback = feedback;
            this.tint = tint;
        }

        /// <summary>Shows the pieces of the run at its blacksmith, and redraws them (and the picks) when called again.</summary>
        public void Show(RunState currentRun, UnitCatalogAsset unitCatalog)
        {
            if (currentRun != run)
            {
                picks.Clear();
            }

            run = currentRun;
            catalog = unitCatalog;
            picks.RemoveAll(location => !run.GearAt(location).HasValue);
            BuildPieces();
            UpdateActions();
            army.Show(run.Prep, catalog, tint);
            panel.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            panel.style.display = DisplayStyle.None;
            picks.Clear();
        }

        private void BuildPieces()
        {
            pieceArea.Clear();
            List<GearLocation> locations = run.GearLocations();
            emptyText.style.display = locations.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            foreach (GearLocation location in locations)
            {
                pieceArea.Add(PieceButton(location, run.GearAt(location).Value));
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

            BuildPieces();
            UpdateActions();
        }

        private void UpdateActions()
        {
            combine.EnableInClassList(REFUSED_CLASS, Check(run.CheckCombine) != RunResult.Ok);
            sacrifice.EnableInClassList(REFUSED_CLASS, Check(run.CheckSacrifice) != RunResult.Ok);
        }

        private RunResult Check(Func<GearLocation, GearLocation, RunResult> check)
        {
            return picks.Count < PICK_COUNT ? RunResult.InvalidGear : check(picks[0], picks[1]);
        }

        private void Combine()
        {
            Act(run.Combine, combine, feedback.GearCombined);
        }

        private void Sacrifice()
        {
            Act(run.Sacrifice, sacrifice, feedback.GearSacrificed);
        }

        /// <summary>Combines or sacrifices the two picks (cleared first, so the run's change redraws the panel without them); a refusal keeps them and says why.</summary>
        private void Act(Func<GearLocation, GearLocation, RunResult> action, Button pressed, ForgeFeedback answer)
        {
            if (run == null)
            {
                return;
            }

            if (picks.Count < PICK_COUNT)
            {
                toast.Show(GameText.Get("blacksmith.error.pick_two"));
                feedback.Refused(pressed);
                return;
            }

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
                feedback.Refused(pressed);
                return;
            }

            VisualElement made = ButtonOf(first.AfterRemoving(second));
            answer(firstCopy, firstArea, secondCopy, secondArea, made, made?.Q<Label>(className: NAME_CLASS)?.text ?? string.Empty);
        }

        /// <summary>The button of the piece at a location, as the panel shows it now (null when there is none).</summary>
        private VisualElement ButtonOf(GearLocation location)
        {
            int index = run.GearLocations().IndexOf(location);
            return index >= 0 && index < pieceArea.childCount ? pieceArea[index] : null;
        }

        /// <summary>A still copy of a piece's button (its look and name, nothing to press), for the feedback to move.</summary>
        private VisualElement CopyOf(GearLocation location)
        {
            var copy = new VisualElement();
            copy.AddToClassList("carve-class");
            copy.AddToClassList(PIECE_CLASS);
            copy.Add(PieceLabel(NAME_CLASS, ButtonOf(location)?.Q<Label>(className: NAME_CLASS)?.text ?? string.Empty));
            return copy;
        }

        private void Leave()
        {
            run?.LeaveBlacksmith();
        }
    }
}
