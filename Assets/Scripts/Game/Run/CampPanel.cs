using System;
using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>The panel of a camp: Rest (restore hearts) or Train (gain XP).</summary>
    public sealed class CampPanel
    {
        private readonly VisualElement panel;
        private readonly Button rest;
        private readonly Button train;
        private readonly StopFeedback feedback;
        private readonly Action<float> hold;
        private RunState run;

        /// <param name="hold">Asks the screen to wait this many seconds before it moves on from the next change, so the feedback can be seen.</param>
        public CampPanel(VisualElement root, StopFeedback feedback, Action<float> hold)
        {
            panel = root.Q("camp-panel");
            this.feedback = feedback;
            this.hold = hold;
            panel.Q<Label>("camp-title").text = GameText.Get("camp.title");
            panel.Q<Label>("camp-text").text = GameText.Get("camp.text");
            rest = panel.Q<Button>("camp-rest");
            train = panel.Q<Button>("camp-train");
            panel.Q<Label>("camp-rest-title").text = GameText.Get("camp.rest");
            panel.Q<Label>("camp-rest-desc").text = GameText.Format("camp.rest_desc", RunRules.CAMP_HEARTS);
            panel.Q<Label>("camp-train-title").text = GameText.Get("camp.train");
            panel.Q<Label>("camp-train-desc").text = GameText.Format("camp.train_desc", RunRules.CAMP_XP);
            rest.clicked += Rest;
            train.clicked += Train;
        }

        public void Show(RunState currentRun)
        {
            run = currentRun;
            panel.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            panel.style.display = DisplayStyle.None;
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
