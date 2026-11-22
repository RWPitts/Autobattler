using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The small panel on the right that describes a unit at its star level: stats, its ability in one line and a note.
    /// It shows whatever <see cref="InspectionController"/> hands it, and offers a Sell button only for the player's own
    /// selected unit.
    /// </summary>
    public sealed class UnitInspector
    {
        private const string ENEMY_NOTE_CLASS = "inspector-note--enemy";

        private readonly CounterGlowSettings counterColors;
        private readonly VisualElement panel;
        private readonly VisualElement icon;
        private readonly Label nameLabel;
        private readonly Label classLabel;
        private readonly Label starLabel;
        private readonly Label strongLabel;
        private readonly Label weakLabel;
        private readonly VisualElement pips;
        private readonly Label hpValue;
        private readonly Label attackValue;
        private readonly Label rangeValue;
        private readonly Label armorValue;
        private readonly Label magicResistValue;
        private readonly Label abilityNameLabel;
        private readonly Label abilityLabel;
        private readonly Label noteLabel;
        private readonly Label mergeLabel;
        private readonly Button sellButton;

        /// <param name="documentRoot">The root of the prep document: the panel sits beside the prep screen, not inside it, so it can show during a fight.</param>
        /// <param name="counterColors">The glow colours of the board; the strong and weak class names in the two counter lines use the same ones.</param>
        public UnitInspector(VisualElement documentRoot, UnitSelection selection, PrepCommands commands, CounterGlowSettings counterColors)
            : this(documentRoot, counterColors)
        {
            sellButton.clicked += () =>
            {
                if (selection.HasSelection && commands.Sell(selection.Slot) == PrepResult.Ok)
                {
                    selection.Clear();
                }
            };
        }

        /// <summary>An inspector that only describes units (no Sell button), for the run screens.</summary>
        public UnitInspector(VisualElement documentRoot, CounterGlowSettings counterColors)
        {
            this.counterColors = counterColors;
            panel = documentRoot.Q("inspector");
            icon = panel.Q("inspector-icon");
            nameLabel = panel.Q<Label>("inspector-name");
            classLabel = panel.Q<Label>("inspector-class");
            starLabel = panel.Q<Label>("inspector-stars");
            strongLabel = panel.Q<Label>("inspector-strong");
            weakLabel = panel.Q<Label>("inspector-weak");
            pips = panel.Q("inspector-pips");
            hpValue = panel.Q<Label>("inspector-hp");
            attackValue = panel.Q<Label>("inspector-attack");
            rangeValue = panel.Q<Label>("inspector-range");
            armorValue = panel.Q<Label>("inspector-armor");
            magicResistValue = panel.Q<Label>("inspector-magic-resist");
            abilityNameLabel = panel.Q<Label>("inspector-ability-name");
            abilityLabel = panel.Q<Label>("inspector-ability");
            noteLabel = panel.Q<Label>("inspector-note");
            mergeLabel = panel.Q<Label>("inspector-merge");

            panel.Q<Label>("inspector-hp-name").text = GameText.Get("inspector.stat.hp");
            panel.Q<Label>("inspector-attack-name").text = GameText.Get("inspector.stat.attack");
            panel.Q<Label>("inspector-range-name").text = GameText.Get("inspector.stat.range");
            panel.Q<Label>("inspector-armor-name").text = GameText.Get("inspector.stat.armor");
            panel.Q<Label>("inspector-magic-resist-name").text = GameText.Get("inspector.stat.magic_resist");

            sellButton = panel.Q<Button>("inspector-sell");
            sellButton.text = GameText.Get("inspector.sell");
        }

        /// <summary>Shows a unit, or hides the panel when there is nothing to show (null).</summary>
        public void Show(InspectorSubject? subject)
        {
            panel.style.display = subject.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            if (!subject.HasValue)
            {
                return;
            }

            InspectorSubject unit = subject.Value;
            UnitDefinition definition = unit.Definition;
            int stars = unit.StarLevel;

            UnitIcons.ShowShape(icon, unit.Sprite, unit.Tint);
            UnitIcons.ShowStars(pips, stars);
            nameLabel.text = GameText.Get(definition.Name);
            classLabel.text = ClassText.NameOf((UnitClass)definition.ClassId);
            starLabel.text = GameText.Format("inspector.star_level", stars);
            var unitClass = (UnitClass)definition.ClassId;
            strongLabel.text = GameText.Format("inspector.counter_strong", Colored(ClassText.NameOf(ClassCounters.StrongVs(unitClass)), counterColors.StrongColor));
            weakLabel.text = GameText.Format("inspector.counter_weak", Colored(ClassText.NameOf(ClassCounters.WeakVs(unitClass)), counterColors.WeakColor));
            hpValue.text = SimulationRules.ScaleByStars(definition.MaxHp, stars).ToString();
            string damageType = GameText.Get(definition.AttackDamageType == DamageType.Magic ? "damage.magic" : "damage.physical");
            attackValue.text = GameText.Format("inspector.attack_value", SimulationRules.ScaleByStars(definition.AttackDamage, stars), damageType);
            rangeValue.text = definition.AttackRange.ToString();
            armorValue.text = definition.Armor.ToString();
            magicResistValue.text = definition.MagicResist.ToString();

            bool hasAbility = definition.Ability != null;
            abilityNameLabel.text = hasAbility ? GameText.Get(definition.Ability.Name) : string.Empty;
            abilityNameLabel.style.display = hasAbility ? DisplayStyle.Flex : DisplayStyle.None;
            abilityLabel.text = AbilitySummary.Build(definition, stars, GameText.Get);

            noteLabel.text = unit.Note;
            noteLabel.EnableInClassList(ENEMY_NOTE_CLASS, unit.IsEnemy);
            mergeLabel.text = unit.MergeStar > 0 ? GameText.Format(unit.MergeHintKey, unit.MergeStar) : string.Empty;
            mergeLabel.style.display = unit.MergeStar > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            sellButton.style.display = unit.CanSell ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private static string Colored(string text, Color color)
        {
            return "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + text + "</color>";
        }
    }
}
