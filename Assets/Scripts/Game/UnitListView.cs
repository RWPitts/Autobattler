using System;
using System.Collections.Generic;
using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The unit list on the right of the screen (GDD 4.1): one row per board unit, in board order (row, then column), with
    /// its portrait, rank, name and gear slots, and the pulsing star while it may pick its promotion branch. Hovering a
    /// row asks for its unit card (<see cref="OnRowHovered"/>) and clicking it selects the unit. Rows are drop targets:
    /// a row stands for its board unit, so gear and training copies dropped on it go to that unit. A worn piece in a row
    /// carries its <see cref="GearLocation"/>, so <see cref="GearDragger"/> can drag it out.
    /// </summary>
    public sealed class UnitListView
    {
        private const string ROW_CLASS = "unit-row";
        private const string SELECTED_ROW_CLASS = "unit-row--selected";
        private const string PORTRAIT_CLASS = "unit-row__portrait";
        private const string ICON_CLASS = "unit-row__icon";
        private const string NAME_CLASS = "unit-row__name";
        private const string GEAR_CLASS = "unit-row__gear";
        private const string BOX_CLASS = "unit-row__box";
        private const string EMPTY_BOX_CLASS = "unit-row__box--empty";
        private const string RANK_CLASS = "rank-holder";
        private const string PROMOTE_CLASS = "promotion-badge";
        private const string CARD_SEE_THROUGH_CLASS = "inspector--see-through";
        private const string TRAINING_TARGET_CLASS = "training-target";

        private readonly PartyContext party;
        private readonly UnitSelection selection;
        private readonly GearPictures pictures;
        private readonly GearTooltip tooltip;
        private readonly PlacementSettings settings;
        private readonly VisualElement panel;
        private readonly VisualElement rowHolder;
        private readonly Label emptyLabel;
        private readonly VisualElement card;
        private readonly List<Row> rows = new List<Row>();
        private Slot? hovered;
        private Slot? trainingSource;
        private bool pulsing;

        /// <summary>The pointer went onto a row (its unit's board slot) or off every row (null).</summary>
        public event Action<Slot?> OnRowHovered;

        /// <param name="root">The screen holding the unit-list markup.</param>
        /// <param name="card">The unit card, which draws over the list and fades while something is dragged over it.</param>
        /// <param name="badgePulseSeconds">Seconds between the swells of the promotion star, as on the board and bench.</param>
        public UnitListView(VisualElement root, VisualElement card, PartyContext party, UnitSelection selection, GearPictures pictures, GearTooltip tooltip, PlacementSettings settings, float badgePulseSeconds)
        {
            this.card = card;
            this.party = party;
            this.selection = selection;
            this.pictures = pictures;
            this.tooltip = tooltip;
            this.settings = settings;
            panel = root.Q("unit-list");
            rowHolder = panel.Q("unit-list-rows");
            emptyLabel = panel.Q<Label>("unit-list-empty");
            panel.Q<Label>("unit-list-title").text = GameText.Get("unitlist.title");
            emptyLabel.text = GameText.Get("unitlist.empty");
            panel.schedule.Execute(TogglePulse).Every((long)(badgePulseSeconds * 1000f));
        }

        /// <summary>Whether a panel point is over the list.</summary>
        public bool Contains(Vector2 panelPoint)
        {
            return panel.resolvedStyle.display == DisplayStyle.Flex && panel.worldBound.Contains(panelPoint);
        }

        /// <summary>Finds the row under a panel point: the board slot of its unit.</summary>
        public bool TryGetRow(Vector2 panelPoint, out Slot slot)
        {
            if (Contains(panelPoint))
            {
                foreach (Row row in rows)
                {
                    if (row.Element.worldBound.Contains(panelPoint))
                    {
                        slot = row.Slot;
                        return true;
                    }
                }
            }

            slot = default;
            return false;
        }

        /// <summary>The board slots of the units the list shows, in list order.</summary>
        public IEnumerable<Slot> Slots
        {
            get
            {
                foreach (Row row in rows)
                {
                    yield return row.Slot;
                }
            }
        }

        /// <summary>Whether the unit in a board slot has a row.</summary>
        public bool HasRow(Slot slot)
        {
            return RowOf(slot).HasValue;
        }

        /// <summary>Where the row of a board unit is on the panel, or the whole list when the unit has no row.</summary>
        public Rect RectOf(Slot slot)
        {
            Row? row = RowOf(slot);
            return row.HasValue ? row.Value.Element.worldBound : panel.worldBound;
        }

        /// <summary>Marks one row as where a drag would land (green if allowed, red if not), or none (null).</summary>
        public void ShowDropTarget(Slot? target, bool isAllowed = true)
        {
            foreach (Row row in rows)
            {
                VisualElement element = row.Element;
                if (target.HasValue && row.Slot.Equals(target.Value))
                {
                    element.style.borderTopColor = element.style.borderBottomColor = element.style.borderLeftColor = element.style.borderRightColor = settings.HighlightColor(isAllowed);
                    element.style.backgroundColor = settings.HighlightFill(isAllowed);
                }
                else
                {
                    element.style.borderTopColor = element.style.borderBottomColor = element.style.borderLeftColor = element.style.borderRightColor = StyleKeyword.Null;
                    element.style.backgroundColor = StyleKeyword.Null;
                }
            }
        }

        public void ShowTrainingTargets(Slot? source)
        {
            trainingSource = source;
            foreach (Row row in rows)
            {
                RefreshTrainingTarget(row.Element, row.Slot);
            }
        }

        private void RefreshTrainingTarget(VisualElement element, Slot slot)
        {
            bool canTrain = trainingSource.HasValue
                && party.State.CheckTrain(trainingSource.Value, slot, out _) == PrepResult.Ok;
            element.EnableInClassList(TRAINING_TARGET_CLASS, canTrain);
        }

        /// <summary>Fades the card so hovered rows and eligible training targets are visible during a drag.</summary>
        public void FollowDrag(Vector2? panelPoint)
        {
            bool showRows = panelPoint.HasValue && (Contains(panelPoint.Value)
                || (trainingSource.HasValue && rows.Exists(row => row.Element.ClassListContains(TRAINING_TARGET_CLASS))));
            card.EnableInClassList(CARD_SEE_THROUGH_CLASS, showRows);
        }

        /// <summary>The gear box at <paramref name="index"/> of a unit's row pops.</summary>
        public void PopGearBox(Slot slot, int index, float popSeconds, float overshoot)
        {
            Row? row = RowOf(slot);
            if (row.HasValue && index >= 0 && index < row.Value.Gear.childCount)
            {
                PanelMotion.Pop(row.Value.Gear[index], popSeconds, overshoot);
            }
        }

        /// <summary>The portrait of a unit's row squashes as if the unit had just landed.</summary>
        public void Squash(Slot slot, float seconds, float amount)
        {
            Row? row = RowOf(slot);
            if (row.HasValue)
            {
                PanelMotion.Squash(row.Value.Portrait, seconds, amount);
            }
        }

        /// <summary>The rank badge of a unit's row pops.</summary>
        public void PopRank(Slot slot, float popSeconds, float overshoot)
        {
            Row? row = RowOf(slot);
            VisualElement badge = row.HasValue ? UnitIcons.RankBadge(row.Value.Rank) : null;
            if (badge != null)
            {
                PanelMotion.Pop(badge, popSeconds, overshoot);
            }
        }

        public void Refresh()
        {
            tooltip.Hide();
            SetHovered(null);
            rows.Clear();
            rowHolder.Clear();
            Roster roster = party.State.Roster;
            for (int row = 0; row < SimulationRules.ROWS_PER_TEAM; row++)
            {
                for (int column = 0; column < SimulationRules.COLUMNS; column++)
                {
                    Slot slot = Slot.Board(new Cell(column, row));
                    OwnedUnit unit = roster.Get(slot);
                    if (unit != null)
                    {
                        AddRow(slot, unit);
                    }
                }
            }

            emptyLabel.style.display = rows.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void AddRow(Slot slot, OwnedUnit unit)
        {
            var element = new VisualElement();
            element.AddToClassList(ROW_CLASS);
            element.EnableInClassList(SELECTED_ROW_CLASS, selection.IsSelected(slot));
            RefreshTrainingTarget(element, slot);

            var portrait = new VisualElement { pickingMode = PickingMode.Ignore };
            portrait.AddToClassList(PORTRAIT_CLASS);
            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList(ICON_CLASS);
            UnitAsset asset = party.Catalog.Get(unit.Entry.Id);
            UnitIcons.ShowShape(icon, asset.PortraitSprite, asset.IconTint(party.PlayerColor));
            portrait.Add(icon);
            var rank = new VisualElement { pickingMode = PickingMode.Ignore };
            rank.AddToClassList(RANK_CLASS);
            UnitIcons.ShowRank(rank, unit.Rank);
            portrait.Add(rank);
            var badge = new VisualElement { pickingMode = PickingMode.Ignore };
            badge.AddToClassList(PROMOTE_CLASS);
            badge.EnableInClassList(PromotionBadges.PULSE_CLASS, pulsing);
            badge.style.display = unit.CanPromote ? DisplayStyle.Flex : DisplayStyle.None;
            portrait.Add(badge);
            element.Add(portrait);

            UnitDefinition definition = party.Catalog.DefinitionOf(unit.Entry.Id, unit.Form);
            var name = new Label(GameText.Get(definition.Name)) { pickingMode = PickingMode.Ignore };
            name.AddToClassList(NAME_CLASS);
            element.Add(name);

            var gear = new VisualElement { pickingMode = PickingMode.Ignore };
            gear.AddToClassList(GEAR_CLASS);
            if (party.State.HasGear)
            {
                for (int i = 0; i < unit.Slots; i++)
                {
                    gear.Add(GearBox(slot, unit, i, definition));
                }
            }

            element.Add(gear);
            element.RegisterCallback<PointerEnterEvent>(_ => SetHovered(slot));
            element.RegisterCallback<PointerLeaveEvent>(_ =>
            {
                if (hovered.HasValue && hovered.Value.Equals(slot))
                {
                    SetHovered(null);
                }
            });
            element.RegisterCallback<ClickEvent>(_ => selection.Select(slot));
            rowHolder.Add(element);
            rows.Add(new Row(slot, element, portrait, rank, gear, badge));
        }

        private VisualElement GearBox(Slot slot, OwnedUnit unit, int index, UnitDefinition definition)
        {
            var box = new VisualElement();
            box.AddToClassList(BOX_CLASS);
            if (index >= unit.Gear.Count)
            {
                box.pickingMode = PickingMode.Ignore;
                box.AddToClassList(EMPTY_BOX_CLASS);
                return box;
            }

            OwnedGear piece = unit.Gear[index];
            box.userData = GearLocation.Worn(slot, index);
            pictures.Show(box, piece);
            tooltip.Attach(box, piece, definition);
            return box;
        }

        private void SetHovered(Slot? slot)
        {
            if (Nullable.Equals(hovered, slot))
            {
                return;
            }

            hovered = slot;
            OnRowHovered?.Invoke(slot);
        }

        private Row? RowOf(Slot slot)
        {
            foreach (Row row in rows)
            {
                if (row.Slot.Equals(slot))
                {
                    return row;
                }
            }

            return null;
        }

        private void TogglePulse()
        {
            pulsing = !pulsing;
            foreach (Row row in rows)
            {
                row.Badge.EnableInClassList(PromotionBadges.PULSE_CLASS, pulsing);
            }
        }

        private readonly struct Row
        {
            public Row(Slot slot, VisualElement element, VisualElement portrait, VisualElement rank, VisualElement gear, VisualElement badge)
            {
                Slot = slot;
                Element = element;
                Portrait = portrait;
                Rank = rank;
                Gear = gear;
                Badge = badge;
            }

            public Slot Slot { get; }
            public VisualElement Element { get; }
            public VisualElement Portrait { get; }
            public VisualElement Rank { get; }
            public VisualElement Gear { get; }
            public VisualElement Badge { get; }
        }
    }
}
