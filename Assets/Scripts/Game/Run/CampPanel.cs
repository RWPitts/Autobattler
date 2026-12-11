using System;
using System.Collections.Generic;
using System.Linq;
using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The panel of a camp: Rest (restore hearts), Class face (a Class face of the player's choice to the spare faces) or
    /// Forge (a gear slot for one unit). With Long Rest a camp gives more than one: the panel stays after a choice, shows the
    /// taken ones greyed and how many are left, and offers Leave to give up the rest.
    /// </summary>
    public sealed class CampPanel
    {
        private const string TAKEN_CLASS = "camp-option--taken";

        private readonly VisualElement panel;
        private readonly Label text;
        private readonly Label choicesLeft;
        private readonly Button leave;
        private readonly Dictionary<CampChoice, Button> choiceButtons = new Dictionary<CampChoice, Button>();
        private readonly VisualElement options;
        private readonly Button rest;
        private readonly Button classFace;
        private readonly Button forge;
        private readonly ClassPicker classPicker;
        private readonly ForgePicker forgePicker;
        private readonly StopFeedback feedback;
        private readonly Action<float> hold;
        private RunState run;
        private UnitCatalogAsset units;
        private bool hasMoreThanOneChoice;
        private bool canLeave;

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
            classFace = panel.Q<Button>("camp-class-face");
            forge = panel.Q<Button>("camp-forge");
            panel.Q<Label>("camp-rest-title").text = GameText.Get("camp.rest");
            panel.Q<Label>("camp-rest-desc").text = GameText.Format("camp.rest_desc", RunRules.CAMP_HEARTS);
            panel.Q<Label>("camp-class-face-title").text = GameText.Get("camp.class_face");
            panel.Q<Label>("camp-class-face-desc").text = GameText.Get("camp.class_face_desc");
            panel.Q<Label>("camp-forge-title").text = GameText.Get("camp.forge");
            panel.Q<Label>("camp-forge-desc").text = GameText.Format("camp.forge_desc", RunRules.MAX_SLOTS);
            choicesLeft = panel.Q<Label>("camp-left");
            leave = panel.Q<Button>("camp-leave");
            leave.text = GameText.Get("camp.leave");
            leave.clicked += Leave;
            choiceButtons[CampChoice.Rest] = rest;
            choiceButtons[CampChoice.ClassFace] = classFace;
            choiceButtons[CampChoice.Forge] = forge;
            foreach (Button option in choiceButtons.Values)
            {
                var taken = new Label(GameText.Get("camp.taken")) { pickingMode = PickingMode.Ignore };
                taken.AddToClassList("camp-option-taken");
                option.Add(taken);
            }

            classPicker = new ClassPicker(panel.Q("camp-class-view"), feedback, hold);
            forgePicker = new ForgePicker(panel, feedback, hold, ShowOptions);
            rest.clicked += Rest;
            classFace.clicked += OpenClassFace;
            forge.clicked += OpenForge;
        }

        /// <param name="unitAssets">Where the forge view finds the party's unit names.</param>
        public void Show(RunState currentRun, UnitCatalogAsset unitAssets)
        {
            run = currentRun;
            units = unitAssets;
            foreach (KeyValuePair<CampChoice, Button> option in choiceButtons)
            {
                option.Value.EnableInClassList(TAKEN_CLASS, run.CampChoicesMade.Contains(option.Key));
            }

            rest.SetEnabled(IsOpen(CampChoice.Rest));
            classFace.SetEnabled(IsOpen(CampChoice.ClassFace));
            forge.SetEnabled(IsOpen(CampChoice.Forge) && run.ForgeChoices().Count > 0);
            int choices = run.Prep.Bonuses.CampChoices;
            int left = choices - run.CampChoicesMade.Count;
            choicesLeft.text = GameText.Format("camp.choices_left", left, choices);
            hasMoreThanOneChoice = choices > 1;
            canLeave = run.CampChoicesMade.Count > 0;
            ShowOptions();
            panel.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            ShowOptions();
            panel.style.display = DisplayStyle.None;
        }

        private bool IsOpen(CampChoice choice)
        {
            return run.CheckCampChoice(choice) == RunResult.Ok;
        }

        private void ShowOptions()
        {
            classPicker.Hide();
            forgePicker.Hide();
            SetOptionsVisible(true);
        }

        /// <summary>The camp's text, its choices left, its options and Leave show together, and hide while the class or forge view is open.</summary>
        private void SetOptionsVisible(bool isVisible)
        {
            DisplayStyle display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
            text.style.display = display;
            options.style.display = display;
            choicesLeft.style.display = isVisible && hasMoreThanOneChoice ? DisplayStyle.Flex : DisplayStyle.None;
            leave.style.display = isVisible && canLeave ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void Leave()
        {
            run?.LeaveCamp();
        }

        private void OpenClassFace()
        {
            if (run == null)
            {
                return;
            }

            SetOptionsVisible(false);
            classPicker.Show(run, FaceKind.Class, 1, run.CampClassFace, ShowOptions);
        }

        private void OpenForge()
        {
            if (run == null)
            {
                return;
            }

            SetOptionsVisible(false);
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
    }
}
