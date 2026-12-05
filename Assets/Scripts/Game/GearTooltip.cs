using System;
using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The small card over a piece of gear the pointer rests on (an Armory chip, a slot on the unit card): its name, its
    /// kind's tag, what it does (greyed where it does nothing on its wearer) and what selling it gives back.
    /// </summary>
    public sealed class GearTooltip
    {
        private const float GAP = 8f;

        private readonly GearCatalog catalog;
        private readonly VisualElement panel;
        private readonly Label nameLabel;
        private readonly Label tagLabel;
        private readonly VisualElement lines;
        private readonly Label priceLabel;
        private readonly Func<RunBonuses> bonuses;

        /// <param name="documentRoot">The root of the prep document: the card sits above the unit card, so it is not inside the prep screen.</param>
        /// <param name="bonuses">The run's leader and boons, which may change sell prices; null (or a null result) for the base prices.</param>
        public GearTooltip(VisualElement documentRoot, GearCatalog catalog, Func<RunBonuses> bonuses)
        {
            this.catalog = catalog;
            this.bonuses = bonuses;
            panel = documentRoot.Q("gear-tooltip");
            nameLabel = panel.Q<Label>("gear-tooltip-name");
            tagLabel = panel.Q<Label>("gear-tooltip-tag");
            lines = panel.Q("gear-tooltip-lines");
            priceLabel = panel.Q<Label>("gear-tooltip-price");
            Hide();
        }

        /// <summary>Shows the card over an element: whenever the pointer enters it, for the piece <paramref name="piece"/> worn by <paramref name="wearer"/> (null for an Armory piece).</summary>
        public void Attach(VisualElement target, OwnedGear piece, UnitDefinition wearer = null)
        {
            target.RegisterCallback<PointerEnterEvent>(_ => Show(piece, target.worldBound, wearer));
            target.RegisterCallback<PointerLeaveEvent>(_ => Hide());
        }

        /// <summary>Shows the card just above <paramref name="anchor"/> (a panel rect).</summary>
        public void Show(OwnedGear piece, Rect anchor, UnitDefinition wearer = null)
        {
            GearCatalogEntry entry = catalog.Find(piece);
            if (entry == null)
            {
                Hide();
                return;
            }

            nameLabel.text = GearText.Name(entry);
            string tag = GearText.Tag(entry.Kind);
            tagLabel.text = tag;
            tagLabel.style.display = string.IsNullOrEmpty(tag) ? DisplayStyle.None : DisplayStyle.Flex;
            GearLineList.Fill(lines, GearText.Lines(entry.Piece, wearer));
            int sellPrice = bonuses()?.SellPrice(entry) ?? entry.SellPrice;
            priceLabel.text = GameText.Format("gear.sell_price", sellPrice);

            panel.style.left = anchor.center.x;
            panel.style.top = anchor.y - GAP;
            panel.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            panel.style.display = DisplayStyle.None;
        }
    }
}
