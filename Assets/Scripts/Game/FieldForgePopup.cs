using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// Field Forge during prep: a Forge button (shown only with the boon, in a run) opens a popup with every piece the
    /// player owns to pick two of, and Combine (two normal pieces, for the usual price) makes one piece with both buffs in
    /// the first pick's place. A greyed Combine would be refused, and pressing it says why. Close returns to prep.
    /// </summary>
    public sealed class FieldForgePopup
    {
        private const string REFUSED_CLASS = "blacksmith-action--refused";

        private readonly BattleFlow loop;
        private readonly Button openButton;
        private readonly VisualElement popup;
        private readonly GearPieceGrid grid;
        private readonly Button combine;
        private readonly Toast toast;
        private readonly PrepFeedback feedback;

        /// <param name="root">The prep screen's root, holding the Forge button.</param>
        /// <param name="documentRoot">The root of the prep document: the popup covers the whole screen.</param>
        public FieldForgePopup(VisualElement root, VisualElement documentRoot, BattleFlow loop, Toast toast, PrepFeedback feedback)
        {
            this.loop = loop;
            this.toast = toast;
            this.feedback = feedback;
            openButton = root.Q<Button>("field-forge-button");
            openButton.Q<Label>("field-forge-button-title").text = GameText.Get("field_forge.button");
            openButton.Q<Label>("field-forge-button-price").text = GameText.Format("price.format", RunRules.COMBINE_COST);
            openButton.clicked += Open;

            popup = documentRoot.Q("field-forge-popup");
            popup.Q<Label>("field-forge-title").text = GameText.Get("field_forge.title");
            popup.Q<Label>("field-forge-subtitle").text = GameText.Get("field_forge.subtitle");
            grid = new GearPieceGrid(popup.Q<ScrollView>("field-forge-pieces").contentContainer, popup.Q<Label>("field-forge-empty"), UpdateCombine);
            combine = popup.Q<Button>("field-forge-combine");
            combine.text = GameText.Format("blacksmith.combine", RunRules.COMBINE_COST);
            combine.clicked += Combine;
            Button close = popup.Q<Button>("field-forge-close");
            close.text = GameText.Get("field_forge.close");
            close.clicked += Close;
            Close();
        }

        public bool IsOpen { get; private set; }

        /// <summary>Shows the Forge button only with Field Forge in a run, and redraws an open popup (the party may have changed).</summary>
        public void Refresh()
        {
            bool hasForge = loop.Run != null && loop.State.Bonuses.CanCombineInPrep;
            openButton.style.display = hasForge ? DisplayStyle.Flex : DisplayStyle.None;
            if (IsOpen && hasForge)
            {
                Redraw();
            }
        }

        public void Close()
        {
            grid.ClearPicks();
            popup.style.display = DisplayStyle.None;
            IsOpen = false;
        }

        private void Open()
        {
            if (loop.Run == null || loop.Phase != BattlePhase.Prep)
            {
                return;
            }

            IsOpen = true;
            Redraw();
            popup.style.display = DisplayStyle.Flex;
        }

        private void Redraw()
        {
            grid.Show(loop.Run, loop.Catalog);
            UpdateCombine();
        }

        private void UpdateCombine()
        {
            combine.EnableInClassList(REFUSED_CLASS, grid.Check(loop.Run.CheckCombine) != RunResult.Ok);
        }

        private void Combine()
        {
            if (grid.Picks.Count < GearPieceGrid.PICK_COUNT)
            {
                toast.Show(GameText.Get("blacksmith.error.pick_two"));
                feedback.Refused(combine);
                return;
            }

            grid.Act(loop.Run.Combine, combine, Forged, toast, feedback.Refused);
            UpdateCombine();
        }

        private void Forged(VisualElement firstCopy, Rect firstArea, VisualElement secondCopy, Rect secondArea, VisualElement made, string madeName)
        {
            feedback.FieldForged(made);
        }
    }
}
