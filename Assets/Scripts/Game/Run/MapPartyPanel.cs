using System;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The party on the map while the player picks the next stop (GDD 4.4): the unit list on the right, the bench and the
    /// Armory along the bottom, and the unit card. Gear is dragged on, between and off units, a bench copy is dragged onto
    /// a unit of its kind to train it, and the selected unit's card offers Release. Each change that goes through is
    /// saved with the run (<see cref="RunState.CommitPartyChanges"/>). Units are not moved, promoted or sold here.
    /// </summary>
    public sealed class MapPartyPanel : IDisposable
    {
        private readonly Func<RunState> run;
        private readonly PartyContext party;
        private readonly UnitSelection selection = new UnitSelection();
        private readonly VisualElement[] strips;
        private readonly GearTooltip tooltip;
        private readonly BenchView bench;
        private readonly ArmoryStrip armory;
        private readonly UnitListView list;
        private readonly MapUnitCard card;
        private readonly MapUnitViews views;
        private readonly MapPartyFeedback feedback;
        private readonly MapUnitDragger dragger;
        private bool isVisible;

        /// <param name="documentRoot">The root of the map's document: gear is dragged from anywhere on it.</param>
        /// <param name="screen">The map screen holding the party's views.</param>
        /// <param name="run">The run being played, or null.</param>
        /// <param name="canAct">Whether the player may change the party now (picking a stop, not during the arrival).</param>
        public MapPartyPanel(VisualElement documentRoot, VisualElement screen, Func<RunState> run, Func<bool> canAct, RunContentAsset content, Color playerColor, Toast toast, PanelEffects effects, SoundPlayer sounds, MapPartySettings settings)
        {
            this.run = run;
            party = new PartyContext(() => run()?.Prep, content.Units, playerColor, canAct);
            var commands = new PrepCommands(() => run().Prep, toast, () => run().CommitPartyChanges());
            GearCatalog gearCatalog = content.BuildGear();
            var pictures = new GearPictures(content.Gear, gearCatalog);
            tooltip = new GearTooltip(documentRoot, gearCatalog, () => run()?.Prep.Bonuses);

            bench = new BenchView(screen, party, selection, settings.Placement);
            armory = new ArmoryStrip(screen, party, pictures, tooltip);
            VisualElement cardElement = documentRoot.Q("inspector");
            list = new UnitListView(screen, cardElement, party, selection, pictures, tooltip, settings.Placement, settings.BadgePulseSeconds);
            strips = new[] { bench.Element, screen.Q("armory"), screen.Q("unit-list") };

            var inspector = new UnitInspector(documentRoot, selection, commands, _ => { }, new InspectorGear(documentRoot, party, pictures, tooltip), new UnitRoadView(documentRoot, settings.BadgePulseSeconds));
            card = new MapUnitCard(party, selection, inspector);
            list.OnRowHovered += slot => card.SetHoveredRow(slot, slot.HasValue ? list.RectOf(slot.Value) : default);

            views = new MapUnitViews(bench, list, settings.Placement);
            new GearDragger(documentRoot, party, selection, commands, new MapUnitTargets(party, list, bench), null, armory, pictures, tooltip, settings.Gear);
            dragger = new MapUnitDragger(screen, party, selection, commands, list, bench, cardElement);

            var gear = new GearFeedback(party, effects, pictures, armory, views, list, sounds, settings.Gear);
            var train = new TrainEffect(effects, views, sounds, null, screen, settings.Train);
            feedback = new MapPartyFeedback(party, views, sounds, gear, train, new ReleaseEffect(effects, settings.Release));
            commands.AttachPartyFeedback(feedback);

            selection.OnChanged += Refresh;
        }

        /// <summary>Shows this run's party (or none).</summary>
        public void Bind(RunState newRun)
        {
            dragger.Cancel();
            feedback.Follow(newRun?.Prep);
            selection.Clear();
            Refresh();
        }

        /// <summary>Shows the party while the player picks a stop, and hides it (letting go of the selection) otherwise.</summary>
        public void SetVisible(bool visible)
        {
            isVisible = visible;
            foreach (VisualElement strip in strips)
            {
                strip.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (!visible)
            {
                dragger.Cancel();
                selection.Clear();
                tooltip.Hide();
                card.Hide();
                return;
            }

            Refresh();
        }

        /// <summary>Draws the party again; a selected unit that is gone (released, or used to train) is let go of first.</summary>
        public void Refresh()
        {
            if (!isVisible || run() == null)
            {
                return;
            }

            if (selection.HasSelection && party.State.Roster.Get(selection.Slot) == null)
            {
                selection.Clear();
                return;
            }

            views.RememberRows();
            bench.Refresh();
            armory.Refresh();
            list.Refresh();
            card.Refresh();
        }

        public void Dispose()
        {
            feedback.Dispose();
        }
    }
}
