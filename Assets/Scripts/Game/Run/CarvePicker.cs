using System;
using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The carve view of a Dice run's camp: pick one of the run's classes and <see cref="RunRules.CARVE_FACES"/> faces of
    /// the Recruit dice that aren't that class, then carve them into it. Picks toggle until Confirm; Back drops them.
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
        private readonly List<int> pickedFaces = new List<int>(RunRules.CARVE_FACES);
        private readonly StopFeedback feedback;
        private readonly Action<float> hold;
        private RunState run;
        private UnitClass? pickedClass;

        /// <param name="back">Returns the camp to its options.</param>
        public CarvePicker(VisualElement root, StopFeedback feedback, Action<float> hold, Action back)
        {
            view = root.Q("camp-carve-view");
            classRow = root.Q("carve-classes");
            confirm = root.Q<Button>("carve-confirm");
            this.feedback = feedback;
            this.hold = hold;
            root.Q<Label>("carve-class-label").text = GameText.Get("camp.carve_pick_class");
            root.Q<Label>("carve-faces-label").text = GameText.Format("camp.carve_pick_faces", RunRules.CARVE_FACES);
            confirm.text = GameText.Get("camp.carve_confirm");
            var backButton = root.Q<Button>("carve-back");
            backButton.text = GameText.Get("camp.carve_back");
            backButton.clicked += back;
            confirm.clicked += Confirm;
            BuildDice(root.Q("carve-dice"));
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
            if (!pickedFaces.Remove(face))
            {
                if (pickedFaces.Count == RunRules.CARVE_FACES)
                {
                    pickedFaces.RemoveAt(0);
                }

                pickedFaces.Add(face);
            }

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
                button.SetEnabled(run.CanCarve(unitClass));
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
            return pickedClass.HasValue
                && pickedFaces.Count == RunRules.CARVE_FACES
                && run.Prep.Dice.CanCarve(pickedClass.Value, pickedFaces[0], pickedFaces[1]);
        }

        private void Confirm()
        {
            if (run == null || !CanConfirm())
            {
                return;
            }

            UnitClass unitClass = pickedClass.Value;
            int faceA = pickedFaces[0];
            int faceB = pickedFaces[1];
            hold(feedback.HoldSeconds);
            if (run.CampCarve(unitClass, faceA, faceB) != RunResult.Ok)
            {
                feedback.Refused(confirm);
                return;
            }

            faceNames[faceA].text = ClassText.NameOf(unitClass);
            faceNames[faceB].text = ClassText.NameOf(unitClass);
            feedback.FacesCarved(faces[faceA], faces[faceB], unitClass);
        }
    }
}
