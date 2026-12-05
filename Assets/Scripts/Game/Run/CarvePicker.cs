using System;
using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// A carve view: pick one of the run's classes and faces of the Recruit dice that aren't that class, then carve them
    /// into it. The <see cref="ICarveRule"/> says how many faces and which (a camp's two, or the Banner-Bearer's one on each
    /// die). Picks toggle until Confirm; Back (when there is one) drops them.
    /// </summary>
    public sealed class CarvePicker
    {
        private const string SELECTED_CLASS = "carve-class--selected";
        private const string SELECTED_FACE = "carve-face--selected";

        private readonly VisualElement view;
        private readonly VisualElement classRow;
        private readonly Button confirm;
        private readonly Button[] faces = new Button[DiceTray.FACE_COUNT];
        private readonly Label[] faceNames = new Label[DiceTray.FACE_COUNT];
        private readonly List<Button> classButtons = new List<Button>();
        private readonly List<int> pickedFaces = new List<int>();
        private readonly ICarveRule rule;
        private readonly StopFeedback feedback;
        private readonly Action<float> hold;
        private RunState run;
        private UnitClass? pickedClass;

        /// <param name="view">The carve view, holding carve-classes, carve-dice, the two labels, carve-confirm and carve-back.</param>
        /// <param name="back">Returns to what opened the view; null hides Back (the carve can't be put off).</param>
        public CarvePicker(VisualElement view, ICarveRule rule, StopFeedback feedback, Action<float> hold, Action back)
        {
            this.view = view;
            this.rule = rule;
            this.feedback = feedback;
            this.hold = hold;
            classRow = view.Q("carve-classes");
            confirm = view.Q<Button>("carve-confirm");
            view.Q<Label>("carve-class-label").text = GameText.Get("camp.carve_pick_class");
            view.Q<Label>("carve-faces-label").text = rule.FacesLabel;
            confirm.text = GameText.Get("camp.carve_confirm");
            var backButton = view.Q<Button>("carve-back");
            backButton.text = GameText.Get("camp.carve_back");
            backButton.style.display = back != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (back != null)
            {
                backButton.clicked += back;
            }

            confirm.clicked += Confirm;
            BuildDice(view.Q("carve-dice"));
        }

        public void Show(RunState currentRun)
        {
            run = currentRun;
            ClearPicks();
            BuildClasses();
            Refresh();
            view.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            ClearPicks();
            view.style.display = DisplayStyle.None;
        }

        private void BuildDice(VisualElement diceRow)
        {
            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                var dieElement = new VisualElement();
                dieElement.AddToClassList("carve-die");
                diceRow.Add(dieElement);
                for (int side = 0; side < RunRules.DIE_FACES; side++)
                {
                    int face = die * RunRules.DIE_FACES + side;
                    var tile = new Button(() => ToggleFace(face));
                    tile.AddToClassList("carve-face");
                    tile.Add(Band());
                    var name = new Label { pickingMode = PickingMode.Ignore };
                    name.AddToClassList("carve-face-name");
                    tile.Add(name);
                    dieElement.Add(tile);
                    faces[face] = tile;
                    faceNames[face] = name;
                }
            }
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
                button.Add(Band());
                var name = new Label(ClassText.NameOf(unitClass)) { pickingMode = PickingMode.Ignore };
                name.AddToClassList("carve-class-name");
                button.Add(name);
                ClassBand.Show(button, unitClass);
                classRow.Add(button);
                classButtons.Add(button);
            }
        }

        private static VisualElement Band()
        {
            var band = new VisualElement { pickingMode = PickingMode.Ignore };
            band.AddToClassList("class-band");
            return band;
        }

        private void PickClass(UnitClass unitClass)
        {
            pickedClass = unitClass;
            pickedFaces.RemoveAll(face => run.Prep.Dice.FaceClass(face) == unitClass);
            Refresh();
        }

        private void ToggleFace(int face)
        {
            rule.Toggle(pickedFaces, face);
            Refresh();
        }

        private void ClearPicks()
        {
            pickedClass = null;
            pickedFaces.Clear();
        }

        private void Refresh()
        {
            foreach (Button button in classButtons)
            {
                var unitClass = (UnitClass)button.userData;
                button.SetEnabled(rule.CanTake(run, unitClass));
                button.EnableInClassList(SELECTED_CLASS, pickedClass == unitClass);
            }

            for (int face = 0; face < faces.Length; face++)
            {
                UnitClass faceClass = run.Prep.Dice.FaceClass(face);
                ShowFace(face, faceClass);
                faces[face].SetEnabled(pickedClass != faceClass);
                faces[face].EnableInClassList(SELECTED_FACE, pickedFaces.Contains(face));
            }

            confirm.SetEnabled(CanConfirm());
        }

        private void ShowFace(int face, UnitClass faceClass)
        {
            ClassBand.Show(faces[face], faceClass);
            faceNames[face].text = ClassText.NameOf(faceClass);
        }

        private bool CanConfirm()
        {
            return pickedClass.HasValue && pickedFaces.Count == rule.FaceCount && rule.CanCarve(run, pickedClass.Value, pickedFaces);
        }

        private void Confirm()
        {
            if (run == null || !CanConfirm())
            {
                return;
            }

            UnitClass unitClass = pickedClass.Value;
            int[] carved = pickedFaces.ToArray();
            hold(feedback.HoldSeconds);
            if (rule.Carve(run, unitClass, carved) != RunResult.Ok)
            {
                feedback.Refused(confirm);
                return;
            }

            var tiles = new List<VisualElement>(carved.Length);
            foreach (int face in carved)
            {
                faceNames[face].text = ClassText.NameOf(unitClass);
                tiles.Add(faces[face]);
            }

            rule.Celebrate(feedback, tiles, unitClass);
        }
    }
}
