using System;
using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The forge view of a camp: one button per unit of the party that can take another gear slot; picking one forges
    /// the slot and ends the camp. Back returns to the camp's options. Plain until the real look.
    /// </summary>
    public sealed class ForgePicker
    {
        private readonly VisualElement view;
        private readonly VisualElement unitRow;
        private readonly StopFeedback feedback;
        private readonly Action<float> hold;
        private RunState run;
        private UnitCatalogAsset units;

        /// <param name="back">Returns the camp to its options.</param>
        public ForgePicker(VisualElement root, StopFeedback feedback, Action<float> hold, Action back)
        {
            view = root.Q("camp-forge-view");
            unitRow = root.Q("forge-units");
            this.feedback = feedback;
            this.hold = hold;
            root.Q<Label>("forge-label").text = GameText.Get("camp.forge_pick");
            var backButton = root.Q<Button>("forge-back");
            backButton.text = GameText.Get("camp.carve_back");
            backButton.clicked += back;
        }

        public void Show(RunState currentRun, UnitCatalogAsset unitAssets)
        {
            run = currentRun;
            units = unitAssets;
            BuildUnits();
            view.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            view.style.display = DisplayStyle.None;
        }

        private void BuildUnits()
        {
            unitRow.Clear();
            foreach (Slot slot in run.ForgeChoices())
            {
                OwnedUnit unit = run.Prep.Roster.Get(slot);
                Slot picked = slot;
                Button button = null;
                button = new Button(() => Forge(picked, button));
                button.AddToClassList("carve-class");
                button.AddToClassList("forge-unit");
                var name = new Label(GameText.Get(units.Get(unit.Entry.Id).NameKey)) { pickingMode = PickingMode.Ignore };
                name.AddToClassList("carve-class-name");
                button.Add(name);
                var slots = new Label(GameText.Format("camp.forge_slots", unit.Slots, RunRules.MAX_SLOTS)) { pickingMode = PickingMode.Ignore };
                slots.AddToClassList("forge-unit-slots");
                button.Add(slots);
                unitRow.Add(button);
            }
        }

        private void Forge(Slot slot, Button pressed)
        {
            if (run == null)
            {
                return;
            }

            hold(feedback.HoldSeconds);
            if (run.CampForge(slot) != RunResult.Ok)
            {
                feedback.Refused(pressed);
            }
        }
    }
}
