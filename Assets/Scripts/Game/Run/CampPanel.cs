using System;
using System.Linq;
using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>The panel of a camp: Rest (restore hearts), Train (gain XP), Carve (faces of the Recruit dice into one class) or Forge (a gear slot for one unit).</summary>
    public sealed class CampPanel
    {
        private readonly VisualElement panel;
        private readonly Label text;
        private readonly VisualElement options;
        private readonly Button rest;
        private readonly Button train;
        private readonly Button carve;
        private readonly Button forge;
        private readonly CarvePicker carvePicker;
        private readonly ForgePicker forgePicker;
        private readonly StopFeedback feedback;
        private readonly Action<float> hold;
        private RunState run;
        private UnitCatalogAsset units;

        /// <param name="hold">Asks the screen to wait this many seconds before it moves on from the next change, so the feedback can be seen.</param>
        public CampPanel(VisualElement root, StopFeedback feedback, Action<float> hold)
        {
            panel = root.Q("camp-panel");
            text = panel.Q<Label>("camp-text");
            options = panel.Q(className: "camp-options");
            this.feedback = feedback;
            this.hold = hold;
            panel.Q<Label>("camp-title").text = GameText.Get("camp.title");
            text.text = GameText.Get("camp.text");
            rest = panel.Q<Button>("camp-rest");
            train = panel.Q<Button>("camp-train");
            carve = panel.Q<Button>("camp-carve");
            forge = panel.Q<Button>("camp-forge");
            panel.Q<Label>("camp-rest-title").text = GameText.Get("camp.rest");
            panel.Q<Label>("camp-rest-desc").text = GameText.Format("camp.rest_desc", RunRules.CAMP_HEARTS);
            panel.Q<Label>("camp-train-title").text = GameText.Get("camp.train");
            panel.Q<Label>("camp-train-desc").text = GameText.Format("camp.train_desc", RunRules.CAMP_XP);
            panel.Q<Label>("camp-carve-title").text = GameText.Get("camp.carve");
            panel.Q<Label>("camp-carve-desc").text = GameText.Format("camp.carve_desc", RunRules.CARVE_FACES);
            panel.Q<Label>("camp-forge-title").text = GameText.Get("camp.forge");
            panel.Q<Label>("camp-forge-desc").text = GameText.Format("camp.forge_desc", RunRules.MAX_SLOTS);
            carvePicker = new CarvePicker(panel, feedback, hold, ShowOptions);
            forgePicker = new ForgePicker(panel, feedback, hold, ShowOptions);
            rest.clicked += Rest;
            train.clicked += Train;
            carve.clicked += OpenCarve;
            forge.clicked += OpenForge;
        }

        /// <param name="unitAssets">Where the forge view finds the party's unit names.</param>
        public void Show(RunState currentRun, UnitCatalogAsset unitAssets)
        {
            run = currentRun;
            units = unitAssets;
            carve.SetEnabled(run.Prep.Classes.Any(run.CanCarve));
            forge.SetEnabled(run.ForgeChoices().Count > 0);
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
            forgePicker.Hide();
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

        private void OpenForge()
        {
            if (run == null)
            {
                return;
            }

            text.style.display = DisplayStyle.None;
            options.style.display = DisplayStyle.None;
            forgePicker.Show(run, units);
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
