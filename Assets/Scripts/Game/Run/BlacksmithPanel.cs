using System;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The panel of a blacksmith: every piece the player owns (in the Armory or worn) as a button to pick, two picks at a
    /// time (<see cref="GearPieceGrid"/>); Combine (two normal pieces, for gold) or Sacrifice (any two, free) makes a new
    /// piece in the first pick's place. Gild opens the Gild picker to turn a plain Class face Gilded, for gold. A button
    /// that would be refused is greyed, and pressing it says why. Your army is under the pieces, then Leave.
    /// </summary>
    public sealed class BlacksmithPanel
    {
        private const string REFUSED_CLASS = "blacksmith-action--refused";

        private readonly VisualElement panel;
        private readonly GearPieceGrid grid;
        private readonly Button combine;
        private readonly Button sacrifice;
        private readonly Button gild;
        private readonly ArmyStrip army;
        private readonly Toast toast;
        private readonly StopFeedback feedback;
        private readonly Color tint;
        private readonly Action openGild;
        private IVisualElementScheduledItem opening;
        private RunState run;
        private UnitCatalogAsset catalog;

        /// <param name="openGild">Opens the Gild picker to gild a face (this panel is hidden for it).</param>
        public BlacksmithPanel(VisualElement root, Toast toast, StopFeedback feedback, Color tint, Action openGild)
        {
            this.openGild = openGild;
            panel = root.Q("blacksmith-panel");
            panel.Q<Label>("blacksmith-title").text = GameText.Get("blacksmith.title");
            panel.Q<Label>("blacksmith-subtitle").text = GameText.Get("blacksmith.subtitle");
            grid = new GearPieceGrid(panel.Q<ScrollView>("blacksmith-pieces").contentContainer, panel.Q<Label>("blacksmith-empty"), UpdateActions);
            combine = panel.Q<Button>("blacksmith-combine");
            combine.text = GameText.Format("blacksmith.combine", RunRules.COMBINE_COST);
            combine.clicked += Combine;
            sacrifice = panel.Q<Button>("blacksmith-sacrifice");
            sacrifice.text = GameText.Get("blacksmith.sacrifice");
            sacrifice.clicked += Sacrifice;
            gild = panel.Q<Button>("blacksmith-gild");
            gild.text = GameText.Format("blacksmith.gild", RunRules.GILD_COST);
            gild.clicked += Gild;
            panel.Q<Label>("blacksmith-gild-note").text = GameText.Format("blacksmith.gild_subtitle", RunRules.GILDED_BONUS_LEVELS, RunRules.GILDED_BONUS_LEVELS * RunRules.TRAINING_BONUS_PERCENT_PER_LEVEL);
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
            run = currentRun;
            catalog = unitCatalog;
            grid.Show(run, catalog);
            UpdateActions();
            army.Show(run.Prep, catalog, tint);
            panel.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            panel.style.display = DisplayStyle.None;
            grid.ClearPicks();
            opening?.Pause();
        }

        private void UpdateActions()
        {
            combine.EnableInClassList(REFUSED_CLASS, grid.Check(run.CheckCombine) != RunResult.Ok);
            sacrifice.EnableInClassList(REFUSED_CLASS, grid.Check(run.CheckSacrifice) != RunResult.Ok);
            gild.EnableInClassList(REFUSED_CLASS, GildPicker.CheckAny(run) != RunResult.Ok);
        }

        /// <summary>Opens the Gild picker once the button has popped, or says why no face can be gilded now.</summary>
        private void Gild()
        {
            if (run == null)
            {
                return;
            }

            RunResult result = GildPicker.CheckAny(run);
            if (result != RunResult.Ok)
            {
                toast.Show(result == RunResult.InvalidChoice ? GameText.Get("blacksmith.error.no_class_face") : RunMessages.For(result));
                feedback.Refused(gild);
                return;
            }

            if (opening != null && opening.isActive)
            {
                return;
            }

            feedback.PlacerOpening(gild);
            opening = gild.schedule.Execute(openGild).StartingIn((long)(feedback.PlacerOpenSeconds * 1000f));
        }

        private void Combine()
        {
            Act(run.Combine, combine, feedback.GearCombined);
        }

        private void Sacrifice()
        {
            Act(run.Sacrifice, sacrifice, feedback.GearSacrificed);
        }

        /// <summary>Combines or sacrifices the two picks (taken out first, so the run's change redraws the grid without them); a refusal keeps them and says why.</summary>
        private void Act(Func<GearLocation, GearLocation, RunResult> action, Button pressed, GearPieceGrid.PickFeedback answer)
        {
            if (run == null)
            {
                return;
            }

            if (grid.Picks.Count < GearPieceGrid.PICK_COUNT)
            {
                toast.Show(GameText.Get("blacksmith.error.pick_two"));
                feedback.Refused(pressed);
                return;
            }

            grid.Act(action, pressed, answer, toast, feedback.Refused);
        }

        private void Leave()
        {
            run?.LeaveBlacksmith();
        }
    }
}
