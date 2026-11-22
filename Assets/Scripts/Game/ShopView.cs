using System;
using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The shop row: 3 cards (click one to buy it, hover one to inspect it), Reroll, the Freeze toggle and Buy XP.
    /// Dropping a unit on the row sells it. It also plays the row's motions: cards sliding in and out, the frozen look.
    /// </summary>
    public sealed class ShopView
    {
        private const string EMPTY_CLASS = "shop-card--empty";
        private const string UNAFFORDABLE_CLASS = "unaffordable";
        private const string FROZEN_CLASS = "freeze-button--on";
        private const string SELL_CLASS = "shop-row--sell";

        private readonly PracticeLoop loop;
        private readonly ShopFeedbackSettings settings;
        private readonly VisualElement row;
        private readonly Label sellLabel;
        private readonly Card[] cards = new Card[RunRules.SHOP_SIZE];
        private readonly int[] badgeStars = new int[RunRules.SHOP_SIZE];
        private readonly Button rerollButton;
        private readonly Label rerollPrice;
        private readonly Button freezeButton;
        private readonly Label freezeState;
        private readonly Button xpButton;
        private readonly Label xpPrice;

        public ShopView(VisualElement root, PracticeLoop loop, PrepCommands commands, ShopFeedbackSettings settings)
        {
            this.loop = loop;
            this.settings = settings;
            row = root.Q("shop-row");
            sellLabel = root.Q<Label>("sell-label");

            for (int i = 0; i < cards.Length; i++)
            {
                int cardIndex = i;
                cards[i] = new Card(root.Q<Button>("shop-card-" + i));
                cards[i].Button.clicked += () => commands.Buy(cardIndex);
                cards[i].Button.RegisterCallback<PointerEnterEvent>(evt => OnCardHovered?.Invoke(cardIndex));
                cards[i].Button.RegisterCallback<PointerLeaveEvent>(evt => OnCardHovered?.Invoke(-1));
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

        /// <summary>Raised with the index of the card the pointer is over, and with -1 when it leaves a card.</summary>
        public event Action<int> OnCardHovered;

        public VisualElement FreezeButton => freezeButton;
        public VisualElement XpButton => xpButton;

        /// <summary>Whether a panel point is over the shop row, where a dropped unit is sold.</summary>
        public bool Contains(Vector2 panelPoint)
        {
            return row.worldBound.Contains(panelPoint);
        }

        /// <summary>Where a card is on the panel.</summary>
        public Rect CardRect(int index)
        {
            return cards[index].Button.worldBound;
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
                ShowCard(cards[i], state.Shop.CardAt(i), state.Gold, state.Shop.IsFrozen);
                ShowBadge(i, state.MergeStarIfBought(i));
            }

            rerollButton.EnableInClassList(UNAFFORDABLE_CLASS, state.Gold < RunRules.REROLL_COST);
            xpButton.EnableInClassList(UNAFFORDABLE_CLASS, state.Gold < RunRules.XP_PURCHASE_COST || state.Party.IsMax);
            bool frozen = state.Shop.IsFrozen;
            freezeButton.EnableInClassList(FROZEN_CLASS, frozen);
            freezeState.text = GameText.Get(frozen ? "toggle.on" : "toggle.off");
        }

        /// <summary>Copies of the cards now showing, laid over them in <paramref name="effects"/>, to slide away once the shop shows new cards.</summary>
        public List<VisualElement> CopyCards(PanelEffects effects)
        {
            var copies = new List<VisualElement>();
            foreach (Card card in cards)
            {
                if (!card.Button.ClassListContains(EMPTY_CLASS))
                {
                    copies.Add(card.CopyOnto(effects));
                }
            }

            return copies;
        }

        /// <summary>Slides the copies from <see cref="CopyCards"/> off to the left, one after another, and removes them.</summary>
        public void SlideOut(PanelEffects effects, List<VisualElement> copies)
        {
            for (int i = 0; i < copies.Count; i++)
            {
                VisualElement copy = copies[i];
                PanelTween.Run(
                    copy,
                    settings.SlideSeconds,
                    progress =>
                    {
                        copy.style.translate = new Translate(-settings.SlideDistance * Easing.InQuad(progress), 0f);
                        copy.style.opacity = 1f - Easing.OutCubic(progress);
                    },
                    () => effects.Discard(copy),
                    i * settings.StaggerSeconds);
            }
        }

        /// <summary>Slides the cards that are showing in from the right, one after another.</summary>
        public void SlideIn()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                VisualElement button = cards[i].Button;
                if (button.ClassListContains(EMPTY_CLASS))
                {
                    continue;
                }

                button.style.opacity = 0f;
                PanelTween.Run(
                    button,
                    settings.SlideSeconds,
                    progress =>
                    {
                        float eased = Easing.OutCubic(progress);
                        button.style.translate = new Translate(settings.SlideDistance * (1f - eased), 0f);
                        button.style.opacity = eased;
                    },
                    () =>
                    {
                        button.style.translate = StyleKeyword.Null;
                        button.style.opacity = StyleKeyword.Null;
                    },
                    i * settings.StaggerSeconds);
            }
        }

        /// <summary>Icy sparkles burst off every card that is showing, for the moment the shop freezes.</summary>
        public void SparkleCards(PanelEffects effects)
        {
            for (int i = 0; i < cards.Length; i++)
            {
                if (!cards[i].Button.ClassListContains(EMPTY_CLASS))
                {
                    effects.Burst(CardRect(i).center, settings.FrostSparkle, settings.FrostSparkleCount, settings.FrostSparkleSpeed, settings.FrostSparkleSize, settings.FrostSparkleSeconds);
                }
            }
        }

        /// <summary>Swells one of the row's buttons once.</summary>
        public void PopButton(VisualElement button)
        {
            PanelMotion.Pulse(button, settings.ButtonPopSeconds, settings.ButtonPopScale);
        }

        /// <summary>Shows the merge badge of a card (2 or 3 star pips) when buying it would complete a merge, and hides it for 0. It pops in when it appears or changes.</summary>
        private void ShowBadge(int index, int stars)
        {
            Card card = cards[index];
            card.Badge.style.display = stars > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (stars > 0)
            {
                UnitIcons.ShowStars(card.BadgePips, stars);
                if (badgeStars[index] != stars)
                {
                    PanelMotion.Pop(card.Badge, settings.BadgePopSeconds, settings.BadgePopOvershoot);
                }
            }

            badgeStars[index] = stars;
        }

        private void ShowCard(Card card, CatalogEntry entry, int gold, bool isFrozen)
        {
            card.Button.EnableInClassList(EMPTY_CLASS, entry == null);
            if (entry == null)
            {
                card.SetFrost(false, settings);
                return;
            }

            UnitIcons.ShowShape(card.Icon, loop.Catalog.Get(entry.Id).BodySprite, loop.PlayerColor);
            card.Name.text = GameText.Get(entry.Id);
            card.Class.text = ClassText.NameOf(entry.Class);
            card.Price.text = GameText.Format("price.format", entry.Price);
            card.Price.EnableInClassList(UNAFFORDABLE_CLASS, gold < entry.Price);
            card.SetFrost(isFrozen, settings);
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
                Badge = button.Q("card-badge");
                BadgePips = button.Q("card-badge-pips");
            }

            public Button Button { get; }
            public VisualElement Icon { get; }
            public Label Name { get; }
            public Label Class { get; }
            public Label Price { get; }
            public VisualElement Badge { get; }
            public VisualElement BadgePips { get; }

            /// <summary>Tints the card icy while the shop is frozen, or puts its normal look back.</summary>
            public void SetFrost(bool isFrozen, ShopFeedbackSettings settings)
            {
                if (isFrozen)
                {
                    Button.style.backgroundColor = settings.FrostFill;
                    Button.style.borderTopColor = Button.style.borderBottomColor = Button.style.borderLeftColor = Button.style.borderRightColor = settings.FrostBorder;
                }
                else
                {
                    Button.style.backgroundColor = StyleKeyword.Null;
                    Button.style.borderTopColor = Button.style.borderBottomColor = Button.style.borderLeftColor = Button.style.borderRightColor = StyleKeyword.Null;
                }
            }

            /// <summary>A plain copy of the card (same look and text) added to the overlay at the card's place.</summary>
            public VisualElement CopyOnto(PanelEffects effects)
            {
                var copy = new VisualElement();
                copy.AddToClassList("shop-card");
                copy.style.marginLeft = copy.style.marginRight = copy.style.marginTop = copy.style.marginBottom = 0f;
                copy.style.backgroundColor = Button.resolvedStyle.backgroundColor;
                copy.style.borderTopColor = copy.style.borderBottomColor = copy.style.borderLeftColor = copy.style.borderRightColor = Button.resolvedStyle.borderTopColor;

                var top = new VisualElement();
                top.AddToClassList("card-top");
                var icon = new VisualElement();
                icon.AddToClassList("card-icon");
                icon.style.backgroundImage = Icon.resolvedStyle.backgroundImage;
                icon.style.unityBackgroundImageTintColor = Icon.resolvedStyle.unityBackgroundImageTintColor;
                top.Add(icon);
                top.Add(Copy(Price, "card-price"));
                copy.Add(top);
                copy.Add(Copy(Name, "card-name"));
                copy.Add(Copy(Class, "card-class"));
                if (Badge.style.display == DisplayStyle.Flex)
                {
                    copy.Add(CopyBadge());
                }

                Rect area = Button.worldBound;
                copy.style.left = area.x;
                copy.style.top = area.y;
                copy.style.width = area.width;
                copy.style.height = area.height;
                effects.Adopt(copy);
                return copy;
            }

            private VisualElement CopyBadge()
            {
                var badge = new VisualElement();
                badge.AddToClassList("card-badge");
                badge.style.display = DisplayStyle.Flex;
                var pips = new VisualElement();
                pips.AddToClassList("card-badge-pips");
                UnitIcons.ShowStars(pips, BadgePips.childCount);
                badge.Add(pips);
                return badge;
            }

            private static Label Copy(Label source, string styleClass)
            {
                var label = new Label(source.text);
                label.AddToClassList(styleClass);
                label.style.color = source.resolvedStyle.color;
                return label;
            }
        }
    }
}
