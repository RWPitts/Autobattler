using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The Armory beside the bench: one chip per piece of gear no unit wears, wrapping and scrolling when there are many
    /// (it has no size limit). Hovering a chip shows the gear card; each chip carries its <see cref="GearLocation"/> so
    /// <see cref="GearDragger"/> can drag it, and the strip is where a dragged worn piece is taken off.
    /// </summary>
    public sealed class ArmoryStrip
    {
        private const string CHIP_CLASS = "gear-chip";
        private const string DROP_CLASS = "armory--drop";
        private const string EMPTY_CLASS = "armory--empty";

        private readonly PartyContext party;
        private readonly GearPictures pictures;
        private readonly GearTooltip tooltip;
        private readonly VisualElement panel;
        private readonly ScrollView list;
        private readonly Label emptyLabel;

        public ArmoryStrip(VisualElement root, PartyContext party, GearPictures pictures, GearTooltip tooltip)
        {
            this.party = party;
            this.pictures = pictures;
            this.tooltip = tooltip;
            panel = root.Q("armory");
            list = panel.Q<ScrollView>("armory-list");
            emptyLabel = panel.Q<Label>("armory-empty");
            panel.Q<Label>("armory-title").text = GameText.Get("armory.title");
            emptyLabel.text = GameText.Get("armory.empty");
        }

        /// <summary>Whether a panel point is over the strip, where a dragged worn piece goes back to the Armory.</summary>
        public bool Contains(Vector2 panelPoint)
        {
            return panel.resolvedStyle.display == DisplayStyle.Flex && panel.worldBound.Contains(panelPoint);
        }

        /// <summary>Marks the strip as where a dragged piece would land, or not.</summary>
        public void ShowDropTarget(bool show)
        {
            panel.EnableInClassList(DROP_CLASS, show);
        }

        /// <summary>The chip of the Armory piece at <paramref name="index"/>, or null when there is none.</summary>
        public VisualElement ChipAt(int index)
        {
            VisualElement chips = list.contentContainer;
            return index >= 0 && index < chips.childCount ? chips[index] : null;
        }

        /// <summary>The middle of the chip at <paramref name="index"/> on the panel, or of the strip while that chip is not laid out yet.</summary>
        public Vector2 ChipCenter(int index)
        {
            Rect bound = ChipAt(index)?.worldBound ?? panel.worldBound;
            if (float.IsNaN(bound.width) || bound.width <= 0f)
            {
                bound = panel.worldBound;
            }

            return bound.center;
        }

        public void Refresh()
        {
            panel.style.display = party.State.HasGear ? DisplayStyle.Flex : DisplayStyle.None;
            tooltip.Hide();
            list.Clear();
            IReadOnlyList<OwnedGear> pieces = party.State.Armory.Pieces;
            panel.EnableInClassList(EMPTY_CLASS, pieces.Count == 0);
            emptyLabel.style.display = pieces.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            for (int i = 0; i < pieces.Count; i++)
            {
                list.Add(Chip(pieces[i], i));
            }
        }

        private VisualElement Chip(OwnedGear piece, int index)
        {
            var chip = new VisualElement { userData = GearLocation.InArmory(index) };
            chip.AddToClassList(CHIP_CLASS);
            pictures.Show(chip, piece);
            tooltip.Attach(chip, piece);
            return chip;
        }
    }
}
