using System;
using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The small panel on the right that describes a unit at its level ("Level N"): stats, its ability (its move) in one line, its class rule and level-11 upgrade, an XP bar for a unit the player owns, its gear during prep, and a note.
    /// It shows whatever <see cref="InspectionController"/> hands it, and offers a Release button only for the player's own
    /// selected unit.
    /// </summary>
    public sealed class UnitInspector
    {
        private const string ENEMY_NOTE_CLASS = "inspector-note--enemy";
        private const string UPGRADE_OFF_CLASS = "inspector-rule-upgrade--off";
        private const float ROW_GAP = 6f;
        private const float SIDE_GAP = 12f;
        private const float SCREEN_MARGIN = 8f;
        private const float MOUSE_WHEEL_SCROLL_SIZE = 60f;

        private readonly VisualElement panel;
        private readonly VisualElement icon;
        private readonly Label nameLabel;
        private readonly Label classLabel;
        private readonly Label rankLabel;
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
        private readonly VisualElement ruleBlock;
        private readonly Label ruleTitleLabel;
        private readonly Label ruleBaseLabel;
        private readonly Label ruleUpgradeLabel;
        private readonly Label ascendedTitleLabel;
        private readonly Label ascendedBaseLabel;
        private readonly Label noteLabel;
        private readonly Label hintLabel;
        private readonly Label capstoneLabel;
        private readonly ScrollView scroll;
        private readonly Button releaseButton;
        private readonly Button promoteButton;
        private readonly Button retrainButton;
        private readonly VisualElement gearRow;
        private readonly InspectorGear gear;
        private readonly UnitRoadView road;
        private Rect? anchorRow;
        private (string Name, Slot? GearSlot, bool IsEnemy, bool IsGrown)? shownKey;

        /// <param name="documentRoot">The root of the prep document: the panel sits beside the prep screen, not inside it, so it can show during a fight.</param>
        /// <param name="openPromotion">Opens the promotion choice for a unit, from the Promote button.</param>
        /// <param name="gear">Shows the gear of the player's own unit.</param>
        /// <param name="road">Shows the road of a unit's levels.</param>
        public UnitInspector(VisualElement documentRoot, UnitSelection selection, PrepCommands commands, Action<Slot> openPromotion, InspectorGear gear, UnitRoadView road)
            : this(documentRoot)
        {
            this.gear = gear;
            this.road = road;
            promoteButton.clicked += () =>
            {
                if (selection.HasSelection)
                {
                    openPromotion(selection.Slot);
                }
            };
            retrainButton.clicked += () =>
            {
                if (selection.HasSelection)
                {
                    commands.Retrain(selection.Slot);
                }
            };
            releaseButton.clicked += () =>
            {
                if (selection.HasSelection && commands.Release(selection.Slot) == PrepResult.Ok)
                {
                    selection.Clear();
                }
            };
        }

        /// <summary>An inspector that only describes units (no Release button), for the run screens.</summary>
        public UnitInspector(VisualElement documentRoot)
        {
            panel = documentRoot.Q("inspector");
            icon = panel.Q("inspector-icon");
            nameLabel = panel.Q<Label>("inspector-name");
            classLabel = panel.Q<Label>("inspector-class");
            rankLabel = panel.Q<Label>("inspector-rank");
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
            ruleBlock = panel.Q("inspector-rule");
            ruleTitleLabel = panel.Q<Label>("inspector-rule-title");
            ruleBaseLabel = panel.Q<Label>("inspector-rule-base");
            ruleUpgradeLabel = panel.Q<Label>("inspector-rule-upgrade");
            ascendedTitleLabel = panel.Q<Label>("inspector-ascended-title");
            ascendedBaseLabel = panel.Q<Label>("inspector-ascended-base");
            noteLabel = panel.Q<Label>("inspector-note");
            hintLabel = panel.Q<Label>("inspector-hint");
            capstoneLabel = panel.Q<Label>("inspector-capstone");

            panel.Q<Label>("inspector-hp-name").text = GameText.Get("inspector.stat.hp");
            panel.Q<Label>("inspector-attack-name").text = GameText.Get("inspector.stat.attack");
            panel.Q<Label>("inspector-range-name").text = GameText.Get("inspector.stat.range");
            panel.Q<Label>("inspector-armor-name").text = GameText.Get("inspector.stat.armor");
            panel.Q<Label>("inspector-magic-resist-name").text = GameText.Get("inspector.stat.magic_resist");

            releaseButton = panel.Q<Button>("inspector-release");
            promoteButton = panel.Q<Button>("inspector-promote");
            promoteButton.text = GameText.Get("promotion.ui.promote");
            retrainButton = panel.Q<Button>("inspector-retrain");
            gearRow = panel.Q("inspector-gear");
            scroll = panel.Q<ScrollView>("inspector-scroll");
            scroll.mouseWheelScrollSize = MOUSE_WHEEL_SCROLL_SIZE;
            panel.RegisterCallback<GeometryChangedEvent>(_ => Place());
            scroll.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => Place());
        }

        /// <summary>
        /// Places the card over the unit list just under a hovered row (just over it in the lower half of the screen) and
        /// lets the pointer pass through it, so the rows under the card still answer the pointer; null puts the card back
        /// in its own place, where it can be clicked. A card that would run off the screen there goes to the left of the list
        /// instead, and any card too tall for its place is moved up until its bottom is on the screen.
        /// </summary>
        public void PlaceBesideRow(Rect? row)
        {
            PickingMode picking = row.HasValue ? PickingMode.Ignore : PickingMode.Position;
            panel.pickingMode = picking;
            releaseButton.pickingMode = picking;
            promoteButton.pickingMode = picking;
            retrainButton.pickingMode = picking;
            SetScrollPicking(picking);
            road?.SetPicking(picking);
            if (gearRow != null)
            {
                gearRow.pickingMode = picking;
                foreach (VisualElement slot in gearRow.Children())
                {
                    slot.pickingMode = picking;
                }
            }

            anchorRow = row;
            Place();
        }

        /// <summary>
        /// The scroll view and its scrollbar take the pointer with the card in its own place (the wheel and the bar's dragger); a
        /// hovered card lets every part of it through. The text inside the scrolling part never takes the pointer; the road's
        /// nodes are set by the road.
        /// </summary>
        private void SetScrollPicking(PickingMode picking)
        {
            VisualElement content = scroll.contentContainer;
            foreach (VisualElement part in scroll.Query<VisualElement>().Build())
            {
                if (part.ClassListContains(UnitRoadView.NODE_CLASS))
                {
                    continue;
                }

                bool isText = part != content && content.Contains(part);
                part.pickingMode = isText ? PickingMode.Ignore : picking;
            }
        }

        /// <summary>
        /// Gives the card its place and the room it has (its maximum height; the part between the XP bar and the buttons scrolls
        /// when the card needs more). In its own place the card keeps its top, under the tabs, and has the screen down to its margin.
        /// Beside a hovered row it goes under the row (over it in the lower half of the screen); a card that doesn't fit in that
        /// room goes to the other side of the row, else to the left of the list, where it has the whole screen height.
        /// </summary>
        private void Place()
        {
            if (panel.parent == null)
            {
                return;
            }

            float screenHeight = panel.parent.layout.height;
            float height = NaturalHeight();
            if (!anchorRow.HasValue)
            {
                panel.style.top = StyleKeyword.Null;
                panel.style.bottom = StyleKeyword.Null;
                panel.style.right = StyleKeyword.Null;
                panel.style.maxHeight = Mathf.Max(0f, screenHeight - panel.layout.y - SCREEN_MARGIN);
                return;
            }

            Rect row = anchorRow.Value;
            float underTop = row.yMax + ROW_GAP;
            float overBottom = row.yMin - ROW_GAP;
            float underRoom = screenHeight - SCREEN_MARGIN - underTop;
            float overRoom = overBottom - SCREEN_MARGIN;
            bool preferUnder = row.center.y < screenHeight * 0.5f;
            float preferredRoom = preferUnder ? underRoom : overRoom;
            float otherRoom = preferUnder ? overRoom : underRoom;
            if (height <= preferredRoom)
            {
                PlaceUnder(preferUnder, underTop, screenHeight - overBottom, preferredRoom);
            }
            else if (height <= otherRoom)
            {
                PlaceUnder(!preferUnder, underTop, screenHeight - overBottom, otherRoom);
            }
            else
            {
                float room = screenHeight - 2f * SCREEN_MARGIN;
                panel.style.right = panel.parent.layout.width - row.xMin + SIDE_GAP;
                panel.style.bottom = StyleKeyword.Auto;
                panel.style.top = Mathf.Clamp(row.y, SCREEN_MARGIN, Mathf.Max(SCREEN_MARGIN, screenHeight - SCREEN_MARGIN - Mathf.Min(height, room)));
                panel.style.maxHeight = room;
            }
        }

        private void PlaceUnder(bool isUnder, float underTop, float overBottomOffset, float room)
        {
            panel.style.right = StyleKeyword.Null;
            panel.style.maxHeight = room;
            if (isUnder)
            {
                panel.style.top = underTop;
                panel.style.bottom = StyleKeyword.Null;
            }
            else
            {
                panel.style.top = StyleKeyword.Auto;
                panel.style.bottom = overBottomOffset;
            }
        }

        /// <summary>The height the card would have with room to spare: its own height plus whatever its scrolling part has to scroll.</summary>
        private float NaturalHeight()
        {
            float hidden = Mathf.Max(0f, scroll.contentContainer.layout.height - scroll.contentViewport.layout.height);
            return panel.layout.height + hidden;
        }

        /// <summary>Shows a unit, or hides the panel when there is nothing to show (null).</summary>
        public void Show(InspectorSubject? subject)
        {
            panel.style.display = subject.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            if (!subject.HasValue)
            {
                shownKey = null;
                road?.Show(null, true);
                return;
            }

            InspectorSubject unit = subject.Value;
            UnitDefinition definition = unit.Definition;
            int rank = unit.Rank;

            UnitIcons.ShowShape(icon, unit.Sprite, unit.Tint);
            UnitIcons.ShowRank(rankBadge, rank);
            nameLabel.text = GameText.Get(definition.Name);
            classLabel.text = TraitText.CardLine(definition.Origin, (UnitClass)definition.ClassId, GameText.Get);
            rankLabel.text = GameText.Format("inspector.rank", rank);
            ShowXp(unit);

            hpValue.text = SimulationRules.ScaleByRank(definition.MaxHp, rank).ToString();
            string damageType = GameText.Get(definition.AttackDamageType == DamageType.Magic ? "damage.magic" : "damage.physical");
            attackValue.text = GameText.Format("inspector.attack_value", SimulationRules.ScaleByRank(definition.AttackDamage, rank), damageType);
            rangeValue.text = ClassRuleText.RangeOf(definition, rank, unit.IsGrown).ToString();
            armorValue.text = definition.Armor.ToString();
            magicResistValue.text = definition.MagicResist.ToString();

            string moveNameKey = AbilitySummary.MoveNameKey(definition);
            bool hasMove = moveNameKey != null;
            abilityNameLabel.text = hasMove ? GameText.Get(moveNameKey) : string.Empty;
            abilityNameLabel.style.display = hasMove ? DisplayStyle.Flex : DisplayStyle.None;
            abilityLabel.text = AbilitySummary.Build(definition, rank, GameText.Get);
            ShowClassRule(unit);
            bool isNewUnit = ScrollToTopForNewUnit(unit);
            road?.Show(unit.Road, isNewUnit);

            gear?.Show(unit);
            noteLabel.text = unit.Note;
            noteLabel.style.display = unit.CanRelease || string.IsNullOrEmpty(unit.Note) ? DisplayStyle.None : DisplayStyle.Flex;
            noteLabel.EnableInClassList(ENEMY_NOTE_CLASS, unit.IsEnemy);
            bool hasHint = !string.IsNullOrEmpty(unit.Hint);
            hintLabel.text = hasHint ? unit.Hint : string.Empty;
            hintLabel.style.display = hasHint ? DisplayStyle.Flex : DisplayStyle.None;
            bool hasCapstone = !string.IsNullOrEmpty(unit.Capstone);
            capstoneLabel.text = hasCapstone ? unit.Capstone : string.Empty;
            capstoneLabel.style.display = hasCapstone ? DisplayStyle.Flex : DisplayStyle.None;
            releaseButton.style.display = unit.CanRelease ? DisplayStyle.Flex : DisplayStyle.None;
            releaseButton.text = ReleaseText.Of(unit.ReleaseRefund);
            promoteButton.style.display = unit.CanPromote ? DisplayStyle.Flex : DisplayStyle.None;
            ShowRetrain(unit.RetrainCheck);
        }

        /// <summary>The scrolling part starts at the top whenever another unit is shown, and keeps its place when the same unit is shown again. True for another unit.</summary>
        private bool ScrollToTopForNewUnit(InspectorSubject unit)
        {
            var key = (unit.Definition.Name, unit.GearSlot, unit.IsEnemy, unit.IsGrown);
            bool isNew = !shownKey.HasValue || !shownKey.Value.Equals(key);
            if (isNew)
            {
                scroll.scrollOffset = Vector2.zero;
                shownKey = key;
            }

            return isNew;
        }

        /// <summary>
        /// The class rule block: the rule and its level-11 upgrade, the upgrade greyed below that level, then the rule taken at
        /// Ascension (another class's rule, which has no upgrade). Hidden for a unit with no class rule.
        /// </summary>
        private void ShowClassRule(InspectorSubject unit)
        {
            bool hasRule = ClassRuleText.HasRule(unit.Definition, unit.IsGrown);
            ruleBlock.style.display = hasRule ? DisplayStyle.Flex : DisplayStyle.None;
            if (!hasRule)
            {
                return;
            }

            var unitClass = (UnitClass)unit.Definition.ClassId;
            ruleTitleLabel.text = ClassRuleText.Title(unitClass);
            ruleBaseLabel.text = ClassRuleText.BaseLine(unitClass);
            ruleUpgradeLabel.text = ClassRuleText.UpgradeLine(unitClass, unit.Rank);
            ruleUpgradeLabel.EnableInClassList(UPGRADE_OFF_CLASS, !ClassRuleText.IsUpgradeOn(unit.Rank));

            UnitClass? ascended = unit.Road?.Picks.Ascended;
            DisplayStyle ascendedDisplay = ascended.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            ascendedTitleLabel.style.display = ascendedDisplay;
            ascendedBaseLabel.style.display = ascendedDisplay;
            if (ascended.HasValue)
            {
                ascendedTitleLabel.text = ClassRuleText.Title(ascended.Value);
                ascendedBaseLabel.text = ClassRuleText.BaseLine(ascended.Value);
            }
        }

        /// <summary>Retrain, with the boon on a promoted unit: pressable, or greyed with the reason it can't be used now.</summary>
        private void ShowRetrain(PrepResult? check)
        {
            retrainButton.style.display = check.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            if (!check.HasValue)
            {
                return;
            }

            bool canRetrain = check.Value == PrepResult.Ok;
            retrainButton.SetEnabled(canRetrain);
            retrainButton.text = canRetrain ? GameText.Get("retrain.button") : GameText.Get(PrepMessages.KeyFor(check.Value) ?? "prep.error.invalid");
        }

        /// <summary>The XP bar of an owned unit: filled by its progress to the next level, with the numbers over it (MAX at the top level).</summary>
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
    }
}
