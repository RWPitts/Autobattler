using System;
using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// A class picker: the run's classes as buttons, then Confirm, for an earned face that carries the class the player
    /// picks (a camp's class face, the Banner-Bearer's faces, a Gilded card, Gilded Path). A taken face plays its
    /// feedback and toast; Back (when there is one) returns to what opened the picker.
    /// </summary>
    public sealed class ClassPicker
    {
        private const string SELECTED_CLASS = "carve-class--selected";

        private readonly VisualElement view;
        private readonly VisualElement classRow;
        private readonly Button confirm;
        private readonly Button backButton;
        private readonly List<Button> classButtons = new List<Button>();
        private readonly StopFeedback feedback;
        private readonly Action<float> hold;
        private RunState run;
        private FaceKind kind;
        private int count;
        private Func<UnitClass, RunResult> take;
        private Action back;
        private Action taken;
        private UnitClass? pickedClass;

        /// <param name="view">The picker's view, holding carve-class-label, carve-classes, carve-back and carve-confirm.</param>
        /// <param name="hold">Asks the screen to wait this many seconds before it moves on from the next change, so the feedback can be seen.</param>
        public ClassPicker(VisualElement view, StopFeedback feedback, Action<float> hold)
        {
            this.view = view;
            this.feedback = feedback;
            this.hold = hold;
            classRow = view.Q("carve-classes");
            view.Q<Label>("carve-class-label").text = GameText.Get("faces.pick_class");
            confirm = view.Q<Button>("carve-confirm");
            confirm.text = GameText.Get("faces.take");
            confirm.clicked += Confirm;
            backButton = view.Q<Button>("carve-back");
            backButton.text = GameText.Get("faces.back");
            backButton.clicked += () => back?.Invoke();
        }

        /// <summary>Shows the run's classes, with none picked.</summary>
        /// <param name="faceKind">The kind of the face the class goes on (Class or Gilded), for the feedback.</param>
        /// <param name="faceCount">How many faces of that class the pick gives.</param>
        /// <param name="takeFace">Gives the face of the picked class; anything but Ok refuses Confirm.</param>
        /// <param name="goBack">What Back does; null hides Back (the pick can't be put off).</param>
        /// <param name="onTaken">Plays after the face's own feedback, when there is more to show; may be null.</param>
        public void Show(RunState currentRun, FaceKind faceKind, int faceCount, Func<UnitClass, RunResult> takeFace, Action goBack = null, Action onTaken = null)
        {
            run = currentRun;
            kind = faceKind;
            count = faceCount;
            take = takeFace;
            back = goBack;
            taken = onTaken;
            pickedClass = null;
            backButton.style.display = back != null ? DisplayStyle.Flex : DisplayStyle.None;
            BuildClasses();
            Refresh();
            view.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            pickedClass = null;
            take = null;
            view.style.display = DisplayStyle.None;
        }

        private void BuildClasses()
        {
            classRow.Clear();
            classButtons.Clear();
            foreach (UnitClass unitClass in run.Prep.Classes)
            {
                UnitClass picked = unitClass;
                var button = new Button(() => PickClass(picked)) { userData = unitClass };
                button.AddToClassList("carve-class");
                var band = new VisualElement { pickingMode = PickingMode.Ignore };
                band.AddToClassList("class-band");
                button.Add(band);
                var name = new Label(ClassText.NameOf(unitClass)) { pickingMode = PickingMode.Ignore };
                name.AddToClassList("carve-class-name");
                button.Add(name);
                ClassBand.Show(button, unitClass);
                classRow.Add(button);
                classButtons.Add(button);
            }
        }

        private void PickClass(UnitClass unitClass)
        {
            pickedClass = unitClass;
            Refresh();
        }

        private void Refresh()
        {
            foreach (Button button in classButtons)
            {
                button.EnableInClassList(SELECTED_CLASS, pickedClass == (UnitClass)button.userData);
            }

            confirm.SetEnabled(pickedClass.HasValue && take != null);
        }

        private void Confirm()
        {
            if (run == null || take == null || !pickedClass.HasValue)
            {
                return;
            }

            UnitClass unitClass = pickedClass.Value;
            int goldBefore = run.Prep.Gold;
            hold(feedback.HoldSeconds);
            if (take(unitClass) != RunResult.Ok)
            {
                feedback.Refused(confirm);
                return;
            }

            take = null;
            confirm.SetEnabled(false);
            feedback.FacesEarned(DieFace.Of(kind, unitClass), count, confirm, run.Prep.Gold < goldBefore);
            taken?.Invoke();
        }
    }
}
