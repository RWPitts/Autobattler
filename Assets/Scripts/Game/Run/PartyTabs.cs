using System;
using System.Globalization;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The party menu's tab bar at the top right of the map, above the unit list: Units &amp; Gear (the party's strips) and
    /// Dice (<see cref="MapDiceTab"/>), whose badge counts the new spare faces. It shows only while the party does; the
    /// scene decides what a pressed tab opens.
    /// </summary>
    public sealed class PartyTabs
    {
        private const string SELECTED_CLASS = "party-tab--selected";

        private readonly VisualElement bar;
        private readonly Button unitsTab;
        private readonly Button diceTab;
        private readonly Label badge;
        private readonly SoundPlayer sounds;
        private readonly DiceTabFeedbackSettings settings;
        private int shownNewFaces;

        public PartyTabs(VisualElement screen, Action unitsChosen, Action diceChosen, SoundPlayer sounds, DiceTabFeedbackSettings settings)
        {
            this.sounds = sounds;
            this.settings = settings;
            bar = screen.Q("party-tabs");
            unitsTab = bar.Q<Button>("party-tab-units");
            diceTab = bar.Q<Button>("party-tab-dice");
            badge = diceTab.Q<Label>("party-tab-badge");
            unitsTab.text = GameText.Get("party.tab.units");
            diceTab.text = GameText.Get("party.tab.dice");
            unitsTab.clicked += unitsChosen;
            diceTab.clicked += diceChosen;
        }

        public void SetVisible(bool visible)
        {
            bar.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Marks the open tab: Dice, or Units &amp; Gear.</summary>
        public void ShowSelected(bool isDiceOpen)
        {
            unitsTab.EnableInClassList(SELECTED_CLASS, !isDiceOpen);
            diceTab.EnableInClassList(SELECTED_CLASS, isDiceOpen);
        }

        /// <summary>Shows the Dice tab's new-faces badge (hidden at 0). A rise pops it with a soft click once the bar is in sight.</summary>
        public void ShowNewFaces(int count)
        {
            badge.text = count.ToString(CultureInfo.InvariantCulture);
            badge.style.display = count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (bar.style.display != DisplayStyle.Flex)
            {
                return;
            }

            if (count > shownNewFaces)
            {
                PanelMotion.Pop(badge, settings.BadgePopSeconds, settings.BadgePopOvershoot);
                sounds.Play(SoundCue.MenuClick);
            }

            shownNewFaces = count;
        }
    }
}
