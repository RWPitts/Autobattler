using System;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// One unit on offer at the merchant or an elite reward: the unit's shape, price (or Free), name, class, rank badge and what pressing it does. It is built from the same card look as the
    /// shop's cards; a card whose unit was taken is shown empty.
    /// </summary>
    public sealed class OfferCard
    {
        private const string EMPTY_CLASS = "shop-card--empty";
        private const string BLOCKED_CLASS = "offer-card--blocked";
        private const string UNAFFORDABLE_CLASS = "unaffordable";

        private readonly Button button;
        private readonly VisualElement icon;
        private readonly Label price;
        private readonly Label name;
        private readonly Label unitClass;
        private readonly VisualElement rank;
        private readonly Label action;

        public OfferCard(Action clicked, Action<bool> hovered)
        {
            button = new Button();
            button.AddToClassList("shop-card");
            button.AddToClassList("offer-card");
            button.clicked += clicked;
            button.RegisterCallback<PointerEnterEvent>(_ => hovered(true));
            button.RegisterCallback<PointerLeaveEvent>(_ => hovered(false));

            var top = new VisualElement { pickingMode = PickingMode.Ignore };
            top.AddToClassList("card-top");
            icon = Child("card-icon");
            price = Label("card-price");
            top.Add(icon);
            top.Add(price);
            button.Add(Child("class-band"));
            button.Add(top);

            name = Label("card-name");
            unitClass = Label("card-class");
            rank = Child("offer-rank");
            action = Label("offer-action");
            button.Add(name);
            button.Add(unitClass);
            button.Add(rank);
            button.Add(action);
        }

        public Button Element => button;

        /// <summary>The unit was taken: the card is an empty slot.</summary>
        public void ShowTaken()
        {
            button.AddToClassList(EMPTY_CLASS);
            ClassBand.Show(button, null);
        }

        /// <param name="actionText">What pressing the card does ("Buy", "Take").</param>
        /// <param name="isBlocked">The unit cannot be taken now for lack of room: the action is shown dimmed (pressing it explains why).</param>
        /// <param name="isUnaffordable">The price is more than the player's gold: it is shown in red.</param>
        public void Show(UnitAsset asset, UnitOffer offer, Color tint, string actionText, bool isBlocked, bool isUnaffordable)
        {
            button.RemoveFromClassList(EMPTY_CLASS);
            button.EnableInClassList(BLOCKED_CLASS, isBlocked);
            UnitIcons.ShowShape(icon, asset.PortraitSprite, asset.IconTint(tint));
            ClassBand.Show(button, asset.UnitClass);
            price.text = offer.Price > 0 ? GameText.Format("price.format", offer.Price) : GameText.Get("reward.free");
            price.EnableInClassList(UNAFFORDABLE_CLASS, isUnaffordable);
            name.text = GameText.Get(asset.NameKey);
            unitClass.text = ClassText.NameOf(asset.UnitClass);
            UnitIcons.ShowRank(rank, offer.Rank);
            action.text = actionText;
        }

        private static VisualElement Child(string styleClass)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.AddToClassList(styleClass);
            return element;
        }

        private static Label Label(string styleClass)
        {
            var label = new Label { pickingMode = PickingMode.Ignore };
            label.AddToClassList(styleClass);
            return label;
        }
    }
}
