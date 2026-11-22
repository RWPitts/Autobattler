using System;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The panel of an event stop: its title and story, and one button per choice. A choice the player cannot take (it would
    /// cost the last life, or gold they lack, or give a unit with a full bench) is greyed out with its reason under it.
    /// </summary>
    public sealed class EventPanel
    {
        private const string UNAVAILABLE_CLASS = "choice--unavailable";

        private readonly VisualElement panel;
        private readonly Label title;
        private readonly Label text;
        private readonly VisualElement choices;
        private readonly Toast toast;
        private readonly StopFeedback feedback;
        private readonly Action<float> hold;
        private RunState run;

        /// <param name="hold">Asks the screen to wait this many seconds before it moves on from the next change, so the feedback can be seen.</param>
        public EventPanel(VisualElement root, Toast toast, StopFeedback feedback, Action<float> hold)
        {
            panel = root.Q("event-panel");
            title = panel.Q<Label>("event-title");
            text = panel.Q<Label>("event-text");
            choices = panel.Q("event-choices");
            this.toast = toast;
            this.feedback = feedback;
            this.hold = hold;
        }

        public void Show(RunState currentRun)
        {
            run = currentRun;
            EventDefinition definition = run.CurrentEvent;
            title.text = GameText.Get(definition.TitleKey);
            text.text = GameText.Get(definition.TextKey);
            choices.Clear();
            for (int i = 0; i < definition.Choices.Count; i++)
            {
                choices.Add(BuildChoice(i, definition.Choices[i]));
            }

            panel.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            panel.style.display = DisplayStyle.None;
        }

        private VisualElement BuildChoice(int index, EventChoice choice)
        {
            RunResult availability = run.CheckEventChoice(index);
            var holder = new VisualElement();
            holder.AddToClassList("choice");
            holder.EnableInClassList(UNAVAILABLE_CLASS, availability != RunResult.Ok);

            var button = new Button { text = GameText.Get(choice.TextKey) };
            button.AddToClassList("choice-button");
            button.SetEnabled(availability == RunResult.Ok);
            button.clicked += () => Choose(index, choice, button);
            holder.Add(button);

            var reason = new Label(availability == RunResult.Ok ? string.Empty : RunMessages.For(availability)) { pickingMode = PickingMode.Ignore };
            reason.AddToClassList("choice-reason");
            holder.Add(reason);
            return holder;
        }

        private void Choose(int index, EventChoice choice, Button button)
        {
            RunResult availability = run.CheckEventChoice(index);
            if (availability != RunResult.Ok)
            {
                toast.Show(RunMessages.For(availability));
                feedback.Refused(button);
                return;
            }

            Rect area = button.worldBound;
            hold(feedback.HoldSeconds);
            if (run.ChooseEvent(index) == RunResult.Ok)
            {
                feedback.EventChosen(choice, area);
            }
        }
    }
}
