using System;
using System.Linq;
using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>The panel of a camp: Rest (restore hearts) or Train (gain XP), and in a Dice run Carve (faces of the Recruit dice into one class).</summary>
    public sealed class CampPanel
    {
        private const string DICE_CARD = "camp-card--dice";

        private readonly VisualElement panel;
        private readonly VisualElement card;
        private readonly Label text;
        private readonly VisualElement options;
        private readonly Button rest;
        private readonly Button train;
        private readonly Button carve;
        private readonly CarvePicker carvePicker;
        private readonly StopFeedback feedback;
        private readonly Action<float> hold;
        private RunState run;

        /// <param name="hold">Asks the screen to wait this many seconds before it moves on from the next change, so the feedback can be seen.</param>
        public CampPanel(VisualElement root, StopFeedback feedback, Action<float> hold)
        {
            panel = root.Q("camp-panel");
            card = panel.Q(className: "camp-card");
            text = panel.Q<Label>("camp-text");
            options = panel.Q(className: "camp-options");
            this.feedback = feedback;
            this.hold = hold;
            panel.Q<Label>("camp-title").text = GameText.Get("camp.title");
            text.text = GameText.Get("camp.text");
            rest = panel.Q<Button>("camp-rest");
            train = panel.Q<Button>("camp-train");
            carve = panel.Q<Button>("camp-carve");
            panel.Q<Label>("camp-rest-title").text = GameText.Get("camp.rest");
            panel.Q<Label>("camp-rest-desc").text = GameText.Format("camp.rest_desc", RunRules.CAMP_HEARTS);
            panel.Q<Label>("camp-train-title").text = GameText.Get("camp.train");
            panel.Q<Label>("camp-train-desc").text = GameText.Format("camp.train_desc", RunRules.CAMP_XP);
            panel.Q<Label>("camp-carve-title").text = GameText.Get("camp.carve");
            panel.Q<Label>("camp-carve-desc").text = GameText.Format("camp.carve_desc", RunRules.CARVE_FACES);
            carvePicker = new CarvePicker(panel, feedback, hold, ShowOptions);
            rest.clicked += Rest;
            train.clicked += Train;
            carve.clicked += OpenCarve;
        }

        public void Show(RunState currentRun)
        {
            run = currentRun;
            bool isDice = run.Prep.Mode == RunMode.Dice;
            card.EnableInClassList(DICE_CARD, isDice);
            carve.style.display = isDice ? DisplayStyle.Flex : DisplayStyle.None;
            carve.SetEnabled(isDice && run.Prep.Classes.Any(run.CanCarve));
            ShowOptions();
            panel.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            ShowOptions();
            panel.style.display = DisplayStyle.None;
        }

        private void ShowOptions()
        {
            carvePicker.Hide();
            text.style.display = DisplayStyle.Flex;
            options.style.display = DisplayStyle.Flex;
        }

        private void OpenCarve()
        {
            if (run == null)
            {
                return;
            }

            text.style.display = DisplayStyle.None;
            options.style.display = DisplayStyle.None;
            carvePicker.Show(run);
        }

        private void Rest()
        {
            if (run == null)
            {
                return;
            }

            var area = rest.worldBound;
            hold(feedback.HoldSeconds);
            if (run.CampRest() == RunResult.Ok)
            {
                feedback.HeartsGained(area.center);
            }
        }

        private void Train()
        {
            if (run == null)
            {
                return;
            }

            var area = train.worldBound;
            hold(feedback.HoldSeconds);
            if (run.CampTrain() == RunResult.Ok)
            {
                feedback.XpGained(area.center, RunRules.CAMP_XP);
            }
        }
    }
}
