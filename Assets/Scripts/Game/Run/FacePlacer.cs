using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The face placer: the 18 faces of the Recruit dice, to pick where a special face goes. A tap picks a face (its tile
    /// shows the new face), Confirm places it, and Back (when the <see cref="IFacePlaceRule"/> allows) backs out. Faces it
    /// can't go on are greyed; a refused Confirm says why.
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
        private RunState run;
        private IFacePlaceRule rule;
        private int? picked;

        public FacePlacer(VisualElement root, Toast toast, StopFeedback feedback)
        {
            this.toast = toast;
            this.feedback = feedback;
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
            picked = picked == face ? (int?)null : face;
            Refresh();
        }

        private void Refresh()
        {
            title.text = rule.Title;
            line.text = FaceText.LineOf(rule.Kind, run.Prep.Bonuses);
            back.style.display = rule.CanGoBack ? DisplayStyle.Flex : DisplayStyle.None;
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

            RunResult result = rule.Place(picked.Value);
            if (result != RunResult.Ok)
            {
                toast.Show(result == RunResult.InvalidChoice ? GameText.Get("face_placer.error.cannot_place") : RunMessages.For(result));
                feedback.Refused(confirm);
            }
        }
    }
}
