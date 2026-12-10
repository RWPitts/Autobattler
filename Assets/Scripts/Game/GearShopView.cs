using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The gear shop in the prep row beside the dice (GDD 4.1): 4 cards of normal pieces (picture, name, tag, what it
    /// does, price; a click buys it into the Armory and leaves the card empty), Reroll and Freeze. Buy XP stays on
    /// <see cref="ShopView"/>.
    /// </summary>
    public sealed class GearShopView
    {
        private const string EMPTY_CLASS = "gear-card--empty";
        private const string CARD_UNAFFORDABLE_CLASS = "gear-card--unaffordable";
        private const string UNAFFORDABLE_CLASS = "unaffordable";
        private const string FROZEN_CLASS = "gear-shop--frozen";

        private readonly BattleFlow loop;
        private readonly GearPictures pictures;
        private readonly VisualElement shop;
        private readonly Card[] cards;
        private readonly Button rerollButton;
        private readonly Button freezeButton;
        private readonly Label freezeTitle;

        public GearShopView(VisualElement root, BattleFlow loop, PrepCommands commands, GearPictures pictures)
        {
            this.loop = loop;
            this.pictures = pictures;
            shop = root.Q("gear-shop");
            cards = new Card[loop.State.GearShop.Size];
            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                cards[i] = new Card(root.Q<Button>("gear-card-" + i));
                cards[i].Button.tooltip = GameText.Get("tutorial.gear_tip");
                cards[i].Button.clicked += () => commands.BuyGear(index);
            }

            rerollButton = root.Q<Button>("gear-reroll-button");
            rerollButton.Q<Label>("gear-reroll-title").text = GameText.Get("shop.reroll");
            rerollButton.Q<Label>("gear-reroll-price").text = GameText.Format("price.format", RunRules.GEAR_REROLL_COST);
            rerollButton.clicked += () => commands.RerollGearShop();

            freezeButton = root.Q<Button>("gear-freeze-button");
            freezeTitle = freezeButton.Q<Label>("gear-freeze-title");
            freezeButton.clicked += () => commands.ToggleGearShopFreeze();
        }

        public int CardCount => cards.Length;
        public VisualElement RerollButton => rerollButton;
        public VisualElement FreezeButton => freezeButton;

        /// <summary>The card at <paramref name="index"/>, for the feedback.</summary>
        public VisualElement CardAt(int index)
        {
            return cards[index].Button;
        }

        /// <summary>The picture holder of the card at <paramref name="index"/>, where a bought piece starts its flight.</summary>
        public VisualElement PictureAt(int index)
        {
            return cards[index].Picture;
        }

        public void Refresh()
        {
            PrepState state = loop.State;
            shop.style.display = state.HasGear ? DisplayStyle.Flex : DisplayStyle.None;
            if (!state.HasGear)
            {
                return;
            }

            for (int i = 0; i < cards.Length; i++)
            {
                ShowCard(cards[i], state.GearShop.CardAt(i), state.GearShop.PriceAt(i), state.Gold);
            }

            rerollButton.EnableInClassList(UNAFFORDABLE_CLASS, state.Gold < RunRules.GEAR_REROLL_COST);
            shop.EnableInClassList(FROZEN_CLASS, state.GearShop.IsFrozen);
            freezeTitle.text = GameText.Get(state.GearShop.IsFrozen ? "shop.unfreeze" : "shop.freeze");
        }

        private void ShowCard(Card card, OwnedGear? piece, int price, int gold)
        {
            GearCatalogEntry entry = piece.HasValue ? loop.State.Gear.Find(piece.Value) : null;
            card.Button.EnableInClassList(EMPTY_CLASS, entry == null);
            card.Button.EnableInClassList(CARD_UNAFFORDABLE_CLASS, entry != null && gold < price);
            if (entry == null)
            {
                pictures.Clear(card.Picture);
                return;
            }

            pictures.Show(card.Picture, piece.Value);
            card.Price.text = GameText.Format("price.format", price);
            card.Price.EnableInClassList(UNAFFORDABLE_CLASS, gold < price);
            card.Name.text = GearText.Name(entry);
            GearLineList.Fill(card.Lines, GearText.Lines(entry.Piece));
        }

        private readonly struct Card
        {
            public Card(Button button)
            {
                Button = button;
                Picture = button.Q("gear-card-picture");
                Price = button.Q<Label>("gear-card-price");
                Name = button.Q<Label>("gear-card-name");
                Lines = button.Q("gear-card-lines");
            }

            public Button Button { get; }
            public VisualElement Picture { get; }
            public Label Price { get; }
            public Label Name { get; }
            public VisualElement Lines { get; }
        }
    }
}
