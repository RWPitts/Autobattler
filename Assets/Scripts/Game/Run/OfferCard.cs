using System;
using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// One piece of gear on offer at the merchant or an elite reward, kept plain: its price (or Free), name, whether it is
    /// Masterwork or an ability piece, and what pressing it does. It is built from the shop's card look; a card whose piece
    /// was taken is shown empty.
    /// </summary>
    public sealed class OfferCard
    {
        private const string EMPTY_CLASS = "shop-card--empty";
        private const string UNAFFORDABLE_CLASS = "unaffordable";

        private readonly Button button;
        private readonly Label price;
        private readonly Label name;
        private readonly Label tag;
        private readonly Label action;

        public OfferCard(Action clicked)
        {
            button = new Button();
            button.AddToClassList("shop-card");
            button.AddToClassList("offer-card");
            button.clicked += clicked;

            var top = new VisualElement { pickingMode = PickingMode.Ignore };
            top.AddToClassList("card-top");
            price = Label("card-price");
            top.Add(price);
            button.Add(top);

            name = Label("card-name");
            tag = Label("card-class");
            action = Label("offer-action");
            button.Add(name);
            button.Add(tag);
            button.Add(action);
        }

        public Button Element => button;

        /// <summary>The piece was taken: the card is an empty slot.</summary>
        public void ShowTaken()
        {
            button.style.display = DisplayStyle.Flex;
            button.AddToClassList(EMPTY_CLASS);
        }

        /// <summary>There is no offer for this card: it is not shown.</summary>
        public void Hide()
        {
            button.style.display = DisplayStyle.None;
        }

        /// <param name="actionText">What pressing the card does ("Buy", "Take").</param>
        /// <param name="isUnaffordable">The price is more than the player's gold: it is shown in red.</param>
        public void Show(GearOffer offer, string actionText, bool isUnaffordable)
        {
            button.style.display = DisplayStyle.Flex;
            button.RemoveFromClassList(EMPTY_CLASS);
            price.text = offer.Price > 0 ? GameText.Format("price.format", offer.Price) : GameText.Get("reward.free");
            price.EnableInClassList(UNAFFORDABLE_CLASS, isUnaffordable);
            name.text = GameText.Get(offer.Entry.Id);
            tag.text = GameText.Get(offer.Entry.Kind == GearKind.Masterwork ? "gear.tag.masterwork" : "gear.tag.ability");
            action.text = actionText;
        }

        private static Label Label(string styleClass)
        {
            var label = new Label { pickingMode = PickingMode.Ignore };
            label.AddToClassList(styleClass);
            return label;
        }
    }
}
