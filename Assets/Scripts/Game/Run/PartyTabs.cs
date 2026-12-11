using System;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The party menu's tab bar at the top right of the map, above the unit list: Units &amp; Gear (the party's strips) and
    /// Dice (<see cref="MapDiceTab"/>). It shows only while the party does; the scene decides what a pressed tab opens.
    /// </summary>
    public sealed class PartyTabs
    {
        private const string SELECTED_CLASS = "party-tab--selected";

        private readonly VisualElement bar;
        private readonly Button unitsTab;
        private readonly Button diceTab;

        public PartyTabs(VisualElement screen, Action unitsChosen, Action diceChosen)
        {
            bar = screen.Q("party-tabs");
            unitsTab = bar.Q<Button>("party-tab-units");
            diceTab = bar.Q<Button>("party-tab-dice");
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
    }
}
