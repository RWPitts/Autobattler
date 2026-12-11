using System;
using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The class pick of a Gilded face over the map or a stop's panel: a Gilded card taken at the merchant or an elite
    /// reward, or each of Gilded Path's faces. It shows the face's name and line over a <see cref="ClassPicker"/>.
    /// </summary>
    public sealed class FaceClassPanel
    {
        private readonly VisualElement panel;
        private readonly Label title;
        private readonly Label line;
        private readonly ClassPicker picker;

        /// <param name="hold">Asks the screen to wait this many seconds before it moves on from the next change, so the feedback can be seen.</param>
        public FaceClassPanel(VisualElement root, StopFeedback feedback, Action<float> hold)
        {
            panel = root.Q("class-panel");
            title = panel.Q<Label>("class-panel-title");
            line = panel.Q<Label>("class-panel-line");
            picker = new ClassPicker(panel.Q("class-panel-view"), feedback, hold);
        }

        /// <summary>Shows the pick of a Gilded face's class.</summary>
        /// <param name="titleText">Which Gilded face the class is for.</param>
        /// <param name="take">Gives the Gilded face of the picked class.</param>
        /// <param name="back">What Back does; null hides Back (the pick can't be put off).</param>
        public void Show(RunState run, string titleText, Func<UnitClass, RunResult> take, Action back)
        {
            title.text = titleText;
            line.text = FaceText.LineOf(FaceKind.Gilded, run.Prep.Bonuses);
            picker.Show(run, FaceKind.Gilded, 1, take, back);
            panel.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            picker.Hide();
            panel.style.display = DisplayStyle.None;
        }
    }
}
