using System;
using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The blacksmith's Gild: the 18 faces of the Recruit dice, to pick the plain Class face that becomes the Gilded face
    /// of its class, for gold. A tap picks a face (its tile shows the Gilded face), Confirm gilds it, and Back returns to
    /// the blacksmith. Faces that can't be gilded are greyed; a refused Confirm says why. A gilded face stamps onto its
    /// tile, and the screen waits for it before it moves on; the picker takes no input until it is shown again.
    /// </summary>
    public sealed class GildPicker
    {
        private readonly VisualElement panel;
        private readonly Label title;
        private readonly Label line;
        private readonly DieFaceGrid grid;
        private readonly Button confirm;
        private readonly Button back;
        private readonly Toast toast;
        private readonly StopFeedback feedback;
        private readonly Action<float> hold;
        private RunState run;
        private Action goBack;
        private int? picked;

        /// <param name="hold">Asks the screen to wait this many seconds before it moves on from the next change, so the stamp can be seen.</param>
        public GildPicker(VisualElement root, Toast toast, StopFeedback feedback, Action<float> hold)
        {
            this.toast = toast;
            this.feedback = feedback;
            this.hold = hold;
            panel = root.Q("gild-panel");
            title = panel.Q<Label>("gild-title");
            line = panel.Q<Label>("gild-line");
            panel.Q<Label>("gild-hint").text = GameText.Get("gild.hint");
            grid = new DieFaceGrid(panel.Q("gild-dice"), Pick);
            confirm = panel.Q<Button>("gild-confirm");
            confirm.text = GameText.Get("gild.confirm");
            confirm.clicked += Confirm;
            back = panel.Q<Button>("gild-back");
            back.text = GameText.Get("gild.back");
            back.clicked += () => goBack?.Invoke();
        }

        /// <summary>Whether any face of the tray can be gilded now (Ok), or why none can: no plain Class face is left, or gold is short.</summary>
        public static RunResult CheckAny(RunState run)
        {
            RunResult reason = RunResult.InvalidChoice;
            for (int face = 0; face < DiceTray.FACE_COUNT; face++)
            {
                RunResult result = run.CheckGild(face);
                if (result == RunResult.Ok)
                {
                    return result;
                }

                if (result != RunResult.InvalidChoice)
                {
                    reason = result;
                }
            }

            return reason;
        }

        /// <summary>Shows the run's dice to gild a face of, with nothing picked.</summary>
        /// <param name="back">Returns to the blacksmith's panel.</param>
        public void Show(RunState currentRun, Action back)
        {
            run = currentRun;
            goBack = back;
            picked = null;
            Refresh();
            panel.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            picked = null;
            goBack = null;
            panel.style.display = DisplayStyle.None;
        }

        private void Pick(int face)
        {
            if (goBack == null)
            {
                return;
            }

            picked = picked == face ? (int?)null : face;
            Refresh();
        }

        private void Refresh()
        {
            title.text = GameText.Format("gild.title", RunRules.GILD_COST);
            line.text = FaceText.LineOf(FaceKind.Gilded, run.Prep.Bonuses);
            back.SetEnabled(true);
            DiceTray dice = run.Prep.Dice;
            for (int face = 0; face < DiceTray.FACE_COUNT; face++)
            {
                DieFace current = dice.FaceOf(face);
                grid.Show(face, picked == face ? DieFace.Of(FaceKind.Gilded, current.Class) : current);
                grid.Tile(face).SetEnabled(run.CheckGild(face) == RunResult.Ok);
                grid.SetPicked(face, picked == face);
            }

            confirm.SetEnabled(picked.HasValue);
        }

        private void Confirm()
        {
            if (goBack == null || !picked.HasValue)
            {
                return;
            }

            int face = picked.Value;
            hold(feedback.HoldSeconds);
            RunResult result = run.Gild(face);
            if (result != RunResult.Ok)
            {
                toast.Show(result == RunResult.InvalidChoice ? GameText.Get("gild.error.cannot_gild") : RunMessages.For(result));
                feedback.Refused(confirm);
                return;
            }

            grid.SetPicked(face, false);
            confirm.SetEnabled(false);
            back.SetEnabled(false);
            feedback.FacePlaced(grid.Tile(face), FaceKind.Gilded, true);
            picked = null;
            goBack = null;
        }
    }
}
