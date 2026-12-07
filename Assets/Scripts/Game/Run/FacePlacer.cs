using System;
using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The face placer: the 18 faces of the Recruit dice, to pick where a special face goes. A tap picks a face (its tile
    /// shows the new face), Confirm places it, and Back (when the <see cref="IFacePlaceRule"/> allows) backs out. Faces it
    /// can't go on are greyed; a refused Confirm says why. A placed face stamps onto its tile, and the screen waits for
    /// it before it moves on; the placer takes no input until it is shown again.
    /// </summary>
    public sealed class FacePlacer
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
        private IFacePlaceRule rule;
        private int? picked;

        /// <param name="hold">Asks the screen to wait this many seconds before it moves on from the next change, so the stamp can be seen.</param>
        public FacePlacer(VisualElement root, Toast toast, StopFeedback feedback, Action<float> hold)
        {
            this.toast = toast;
            this.feedback = feedback;
            this.hold = hold;
            panel = root.Q("face-panel");
            title = panel.Q<Label>("face-placer-title");
            line = panel.Q<Label>("face-placer-line");
            panel.Q<Label>("face-placer-hint").text = GameText.Get("face_placer.hint");
            grid = new DieFaceGrid(panel.Q("face-placer-dice"), Pick);
            confirm = panel.Q<Button>("face-placer-confirm");
            confirm.text = GameText.Get("face_placer.confirm");
            confirm.clicked += Confirm;
            back = panel.Q<Button>("face-placer-back");
            back.text = GameText.Get("face_placer.back");
            back.clicked += () => rule?.Back();
        }

        /// <summary>Shows the run's dice to place a face on by this rule, with nothing picked; called again, it redraws.</summary>
        public void Show(RunState currentRun, IFacePlaceRule placeRule)
        {
            run = currentRun;
            rule = placeRule;
            picked = null;
            Refresh();
            panel.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            picked = null;
            rule = null;
            panel.style.display = DisplayStyle.None;
        }

        private void Pick(int face)
        {
            if (rule == null)
            {
                return;
            }

            picked = picked == face ? (int?)null : face;
            Refresh();
        }

        private void Refresh()
        {
            title.text = rule.Title;
            line.text = FaceText.LineOf(rule.Kind, run.Prep.Bonuses);
            back.style.display = rule.CanGoBack ? DisplayStyle.Flex : DisplayStyle.None;
            back.SetEnabled(true);
            DiceTray dice = run.Prep.Dice;
            for (int face = 0; face < DiceTray.FACE_COUNT; face++)
            {
                DieFace current = dice.FaceOf(face);
                grid.Show(face, picked == face ? DieFace.Of(rule.Kind, current.Class) : current);
                grid.Tile(face).SetEnabled(rule.Check(face) == RunResult.Ok);
                grid.SetPicked(face, picked == face);
            }

            confirm.SetEnabled(picked.HasValue);
        }

        private void Confirm()
        {
            if (rule == null || !picked.HasValue)
            {
                return;
            }

            int face = picked.Value;
            FaceKind kind = rule.Kind;
            int goldBefore = run.Prep.Gold;
            hold(feedback.HoldSeconds);
            RunResult result = rule.Place(face);
            if (result != RunResult.Ok)
            {
                toast.Show(result == RunResult.InvalidChoice ? GameText.Get("face_placer.error.cannot_place") : RunMessages.For(result));
                feedback.Refused(confirm);
                return;
            }

            Stamp(face, kind, run.Prep.Gold < goldBefore);
        }

        /// <summary>The placed face stamps onto its tile; the placer then waits, without input, for the screen to move on (Gilded Path's title shows its new count at once).</summary>
        private void Stamp(int face, FaceKind kind, bool isPaid)
        {
            grid.SetPicked(face, false);
            confirm.SetEnabled(false);
            back.SetEnabled(false);
            feedback.FacePlaced(grid.Tile(face), kind, isPaid);
            if (run.PlacingFace.HasValue && rule.Title != title.text)
            {
                title.text = rule.Title;
                feedback.CountedDown(title);
            }

            picked = null;
            rule = null;
        }
    }
}
