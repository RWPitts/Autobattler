using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The small panel on the right that describes a unit at its rank: stats, its ability (its move) in one line, an XP bar for a unit the player owns, and a note.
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
        private readonly Label rankLabel;
        private readonly VisualElement countersRow;
        private readonly Label strongLabel;
        private readonly Label weakLabel;
        private readonly VisualElement rankBadge;
        private readonly VisualElement xpBar;
        private readonly VisualElement xpFill;
        private readonly Label xpText;
        private readonly Label hpValue;
        private readonly Label attackValue;
        private readonly Label rangeValue;
        private readonly Label armorValue;
        private readonly Label magicResistValue;
        private readonly Label abilityNameLabel;
        private readonly Label abilityLabel;
        private readonly Label noteLabel;
        private readonly Label hintLabel;
        private readonly Button sellButton;
        private readonly Label woundedLabel;
        private readonly Button healButton;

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
            healButton.clicked += () =>
            {
                if (selection.HasSelection)
                {
                    commands.Heal(selection.Slot);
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
            rankLabel = panel.Q<Label>("inspector-rank");
            countersRow = panel.Q("inspector-counters");
            strongLabel = panel.Q<Label>("inspector-strong");
            weakLabel = panel.Q<Label>("inspector-weak");
            rankBadge = panel.Q("inspector-rank-badge");
            xpBar = panel.Q("inspector-xp");
            xpFill = panel.Q("inspector-xp-fill");
            xpText = panel.Q<Label>("inspector-xp-text");
            hpValue = panel.Q<Label>("inspector-hp");
            attackValue = panel.Q<Label>("inspector-attack");
            rangeValue = panel.Q<Label>("inspector-range");
            armorValue = panel.Q<Label>("inspector-armor");
            magicResistValue = panel.Q<Label>("inspector-magic-resist");
            abilityNameLabel = panel.Q<Label>("inspector-ability-name");
            abilityLabel = panel.Q<Label>("inspector-ability");
            noteLabel = panel.Q<Label>("inspector-note");
            hintLabel = panel.Q<Label>("inspector-hint");

            panel.Q<Label>("inspector-hp-name").text = GameText.Get("inspector.stat.hp");
            panel.Q<Label>("inspector-attack-name").text = GameText.Get("inspector.stat.attack");
            panel.Q<Label>("inspector-range-name").text = GameText.Get("inspector.stat.range");
            panel.Q<Label>("inspector-armor-name").text = GameText.Get("inspector.stat.armor");
            panel.Q<Label>("inspector-magic-resist-name").text = GameText.Get("inspector.stat.magic_resist");

            sellButton = panel.Q<Button>("inspector-sell");
            sellButton.text = GameText.Get("inspector.sell");
            woundedLabel = panel.Q<Label>("inspector-wounded");
            woundedLabel.text = GameText.Get("inspector.wounded");
            healButton = panel.Q<Button>("inspector-heal");
            healButton.text = GameText.Format("inspector.heal", RunRules.HEAL_COST);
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
            int rank = unit.Rank;

            UnitIcons.ShowShape(icon, unit.Sprite, unit.Tint);
            UnitIcons.ShowRank(rankBadge, rank);
            nameLabel.text = GameText.Get(definition.Name);
            classLabel.text = ClassText.NameOf((UnitClass)definition.ClassId);
            rankLabel.text = GameText.Format("inspector.rank", rank);
            ShowXp(unit);
            var unitClass = (UnitClass)definition.ClassId;
            bool hasCounters = ClassCounters.HasCounters(unitClass);
            countersRow.style.display = hasCounters ? DisplayStyle.Flex : DisplayStyle.None;
            if (hasCounters)
            {
                strongLabel.text = GameText.Format("inspector.counter_strong", Colored(ClassText.NameOf(ClassCounters.StrongVs(unitClass)), counterColors.StrongColor));
                weakLabel.text = GameText.Format("inspector.counter_weak", Colored(ClassText.NameOf(ClassCounters.WeakVs(unitClass)), counterColors.WeakColor));
            }

            hpValue.text = SimulationRules.ScaleByRank(definition.MaxHp, rank).ToString();
            string damageType = GameText.Get(definition.AttackDamageType == DamageType.Magic ? "damage.magic" : "damage.physical");
            attackValue.text = GameText.Format("inspector.attack_value", SimulationRules.ScaleByRank(definition.AttackDamage, rank), damageType);
            rangeValue.text = definition.AttackRange.ToString();
            armorValue.text = definition.Armor.ToString();
            magicResistValue.text = definition.MagicResist.ToString();

            string moveNameKey = AbilitySummary.MoveNameKey(definition);
            bool hasMove = moveNameKey != null;
            abilityNameLabel.text = hasMove ? GameText.Get(moveNameKey) : string.Empty;
            abilityNameLabel.style.display = hasMove ? DisplayStyle.Flex : DisplayStyle.None;
            abilityLabel.text = AbilitySummary.Build(definition, rank, GameText.Get);

            noteLabel.text = unit.Note;
            noteLabel.EnableInClassList(ENEMY_NOTE_CLASS, unit.IsEnemy);
            bool hasHint = !string.IsNullOrEmpty(unit.Hint);
            hintLabel.text = hasHint ? unit.Hint : string.Empty;
            hintLabel.style.display = hasHint ? DisplayStyle.Flex : DisplayStyle.None;
            sellButton.style.display = unit.CanSell ? DisplayStyle.Flex : DisplayStyle.None;
            woundedLabel.style.display = unit.IsWounded ? DisplayStyle.Flex : DisplayStyle.None;
            healButton.style.display = unit.CanHeal ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>The XP bar of an owned unit: filled by its progress to the next rank, with the numbers over it (MAX at the top rank).</summary>
        private void ShowXp(InspectorSubject unit)
        {
            xpBar.style.display = unit.ShowsXp ? DisplayStyle.Flex : DisplayStyle.None;
            if (!unit.ShowsXp)
            {
                return;
            }

            bool isMax = unit.XpToNext == 0;
            xpFill.style.width = Length.Percent(isMax ? 100f : 100f * unit.Xp / unit.XpToNext);
            xpText.text = isMax ? GameText.Get("xp.max") : GameText.Format("xp.label", unit.Xp, unit.XpToNext);
        }

        private static string Colored(string text, Color color)
        {
            return "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + text + "</color>";
        }
    }
}
