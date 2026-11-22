using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>The shop row: 3 cards (click one to buy it), Reroll, the Freeze toggle and Buy XP. Dropping a unit on the row sells it.</summary>
    public sealed class ShopView
    {
        private const string EMPTY_CLASS = "shop-card--empty";
        private const string UNAFFORDABLE_CLASS = "unaffordable";
        private const string FROZEN_CLASS = "freeze-button--on";
        private const string SELL_CLASS = "shop-row--sell";

        private readonly PracticeLoop loop;
        private readonly VisualElement row;
        private readonly Label sellLabel;
        private readonly Card[] cards = new Card[RunRules.SHOP_SIZE];
        private readonly Button rerollButton;
        private readonly Label rerollPrice;
        private readonly Button freezeButton;
        private readonly Label freezeState;
        private readonly Button xpButton;
        private readonly Label xpPrice;

        public ShopView(VisualElement root, PracticeLoop loop, PrepCommands commands)
        {
            this.loop = loop;
            row = root.Q("shop-row");
            sellLabel = root.Q<Label>("sell-label");

            for (int i = 0; i < cards.Length; i++)
            {
                int cardIndex = i;
                cards[i] = new Card(root.Q<Button>("shop-card-" + i));
                cards[i].Button.clicked += () => commands.Buy(cardIndex);
            }

            rerollButton = root.Q<Button>("reroll-button");
            rerollPrice = rerollButton.Q<Label>("reroll-price");
            rerollButton.Q<Label>("reroll-title").text = GameText.Get("shop.reroll");
            rerollPrice.text = GameText.Format("price.format", RunRules.REROLL_COST);
            rerollButton.clicked += () => commands.Reroll();

            freezeButton = root.Q<Button>("freeze-button");
            freezeState = freezeButton.Q<Label>("freeze-state");
            freezeButton.Q<Label>("freeze-title").text = GameText.Get("shop.freeze");
            freezeButton.clicked += commands.ToggleFreeze;

            xpButton = root.Q<Button>("xp-button");
            xpPrice = xpButton.Q<Label>("xp-price");
            xpButton.Q<Label>("xp-title").text = GameText.Get("shop.xp");
            xpPrice.text = GameText.Format("price.format", RunRules.XP_PURCHASE_COST);
            xpButton.clicked += () => commands.BuyXp();
        }

        /// <summary>Whether a panel point is over the shop row, where a dropped unit is sold.</summary>
        public bool Contains(Vector2 panelPoint)
        {
            return row.worldBound.Contains(panelPoint);
        }

        /// <summary>Shows or hides the "Sell for Ng" cover over the row while a unit is dragged over it.</summary>
        public void ShowSellPreview(bool show, int refund = 0)
        {
            row.EnableInClassList(SELL_CLASS, show);
            if (show)
            {
                sellLabel.text = GameText.Format("shop.sell_preview", refund);
            }
        }

        public void Refresh()
        {
            PrepState state = loop.State;
            for (int i = 0; i < cards.Length; i++)
            {
                ShowCard(cards[i], state.Shop.CardAt(i), state.Gold);
            }

            rerollButton.EnableInClassList(UNAFFORDABLE_CLASS, state.Gold < RunRules.REROLL_COST);
            xpButton.EnableInClassList(UNAFFORDABLE_CLASS, state.Gold < RunRules.XP_PURCHASE_COST || state.Party.IsMax);
            bool frozen = state.Shop.IsFrozen;
            freezeButton.EnableInClassList(FROZEN_CLASS, frozen);
            freezeState.text = GameText.Get(frozen ? "toggle.on" : "toggle.off");
        }

        private void ShowCard(Card card, CatalogEntry entry, int gold)
        {
            card.Button.EnableInClassList(EMPTY_CLASS, entry == null);
            if (entry == null)
            {
                return;
            }

            UnitIcons.ShowShape(card.Icon, loop.Catalog.Get(entry.Id).BodySprite, loop.PlayerColor);
            card.Name.text = GameText.Get(entry.Id);
            card.Class.text = ClassText.NameOf(entry.Class);
            card.Price.text = GameText.Format("price.format", entry.Price);
            card.Price.EnableInClassList(UNAFFORDABLE_CLASS, gold < entry.Price);
        }

        private readonly struct Card
        {
            public Card(Button button)
            {
                Button = button;
                Icon = button.Q("card-icon");
                Name = button.Q<Label>("card-name");
                Class = button.Q<Label>("card-class");
                Price = button.Q<Label>("card-price");
            }

            public Button Button { get; }
            public VisualElement Icon { get; }
            public Label Name { get; }
            public Label Class { get; }
            public Label Price { get; }
        }
    }
}
