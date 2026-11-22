using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>The small panel on the right that describes the selected unit at its star level and sells it on request.</summary>
    public sealed class UnitInspector
    {
        private readonly PracticeLoop loop;
        private readonly UnitSelection selection;
        private readonly VisualElement panel;
        private readonly VisualElement icon;
        private readonly Label nameLabel;
        private readonly Label classLabel;
        private readonly Label starLabel;
        private readonly VisualElement pips;
        private readonly Label hpValue;
        private readonly Label attackValue;
        private readonly Label rangeValue;
        private readonly Label armorValue;
        private readonly Label magicResistValue;
        private readonly Label refundLabel;

        public UnitInspector(VisualElement root, PracticeLoop loop, UnitSelection selection, PrepCommands commands)
        {
            this.loop = loop;
            this.selection = selection;
            panel = root.Q("inspector");
            icon = panel.Q("inspector-icon");
            nameLabel = panel.Q<Label>("inspector-name");
            classLabel = panel.Q<Label>("inspector-class");
            starLabel = panel.Q<Label>("inspector-stars");
            pips = panel.Q("inspector-pips");
            hpValue = panel.Q<Label>("inspector-hp");
            attackValue = panel.Q<Label>("inspector-attack");
            rangeValue = panel.Q<Label>("inspector-range");
            armorValue = panel.Q<Label>("inspector-armor");
            magicResistValue = panel.Q<Label>("inspector-magic-resist");
            refundLabel = panel.Q<Label>("inspector-refund");

            panel.Q<Label>("inspector-hp-name").text = GameText.Get("inspector.stat.hp");
            panel.Q<Label>("inspector-attack-name").text = GameText.Get("inspector.stat.attack");
            panel.Q<Label>("inspector-range-name").text = GameText.Get("inspector.stat.range");
            panel.Q<Label>("inspector-armor-name").text = GameText.Get("inspector.stat.armor");
            panel.Q<Label>("inspector-magic-resist-name").text = GameText.Get("inspector.stat.magic_resist");

            Button sellButton = panel.Q<Button>("inspector-sell");
            sellButton.text = GameText.Get("inspector.sell");
            sellButton.clicked += () =>
            {
                if (selection.HasSelection && commands.Sell(selection.Slot) == PrepResult.Ok)
                {
                    selection.Clear();
                }
            };
        }

        public void Refresh()
        {
            OwnedUnit unit = selection.HasSelection ? loop.State.Roster.Get(selection.Slot) : null;
            panel.style.display = unit == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (unit == null)
            {
                return;
            }

            UnitAsset asset = loop.Catalog.Get(unit.Entry.Id);
            UnitDefinition definition = asset.ToDefinition();
            int stars = unit.StarLevel;

            UnitIcons.ShowShape(icon, asset.BodySprite, loop.PlayerColor);
            UnitIcons.ShowStars(pips, stars);
            nameLabel.text = GameText.Get(unit.Entry.Id);
            classLabel.text = ClassText.NameOf(unit.Entry.Class);
            starLabel.text = GameText.Format("inspector.star_level", stars);
            hpValue.text = SimulationRules.ScaleByStars(definition.MaxHp, stars).ToString();
            string damageType = GameText.Get(definition.AttackDamageType == DamageType.Magic ? "damage.magic" : "damage.physical");
            attackValue.text = GameText.Format("inspector.attack_value", SimulationRules.ScaleByStars(definition.AttackDamage, stars), damageType);
            rangeValue.text = definition.AttackRange.ToString();
            armorValue.text = definition.Armor.ToString();
            magicResistValue.text = definition.MagicResist.ToString();
            refundLabel.text = GameText.Format("inspector.refund", unit.GoldSpent);
        }
    }
}
