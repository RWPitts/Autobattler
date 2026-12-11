using System;
using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// An earned face card on offer at the merchant or an elite reward, beside the gear: a gold edge, the face's picture
    /// (a Gilded card shows the gold frame), its name and line, its price (or Free) and what pressing it does. A card
    /// already taken is shown empty.
    /// </summary>
    public sealed class FaceOfferCard
    {
        private const string EMPTY_CLASS = "shop-card--empty";
        private const string UNAFFORDABLE_CLASS = "unaffordable";

        private readonly Button button;
        private readonly Label price;
        private readonly VisualElement tile;
        private readonly VisualElement art;
        private readonly Label name;
        private readonly Label line;
        private readonly Label action;

        public FaceOfferCard(Action clicked)
        {
            button = new Button();
            button.AddToClassList("shop-card");
            button.AddToClassList("offer-card");
            button.AddToClassList("face-offer-card");
            button.clicked += clicked;

            var top = new VisualElement { pickingMode = PickingMode.Ignore };
            top.AddToClassList("card-top");
            price = Label("card-price");
            top.Add(price);
            tile = Part("face-card-tile");
            art = Part("face-art");
            tile.Add(art);
            tile.Add(Part("face-frame"));
            top.Add(tile);
            button.Add(top);

            name = Label("card-name");
            line = Label("face-card-line");
            action = Label("offer-action");
            button.Add(name);
            button.Add(line);
            button.Add(action);
        }

        public Button Element => button;

        /// <summary>The card was taken: it is an empty slot.</summary>
        public void ShowTaken()
        {
            button.style.display = DisplayStyle.Flex;
            button.AddToClassList(EMPTY_CLASS);
        }

        /// <summary>There is no face card for this slot: it is not shown.</summary>
        public void Hide()
        {
            button.style.display = DisplayStyle.None;
        }

        /// <param name="actionText">What pressing the card does ("Buy", "Take").</param>
        /// <param name="isUnaffordable">The price is more than the player's gold: it is shown in red.</param>
        /// <param name="bonuses">The run's bonuses, for the numbers in the face's line.</param>
        public void Show(FaceOffer offer, string actionText, bool isUnaffordable, RunBonuses bonuses)
        {
            button.style.display = DisplayStyle.Flex;
            button.RemoveFromClassList(EMPTY_CLASS);
            price.text = offer.Price > 0 ? GameText.Format("price.format", offer.Price) : GameText.Get("reward.free");
            price.EnableInClassList(UNAFFORDABLE_CLASS, isUnaffordable);
            action.EnableInClassList(UNAFFORDABLE_CLASS, isUnaffordable);
            FaceLook.Show(tile, art, offer.Kind, null);
            name.text = FaceText.KindName(offer.Kind);
            line.text = FaceText.LineOf(offer.Kind, bonuses);
            action.text = actionText;
        }

        private static Label Label(string styleClass)
        {
            var label = new Label { pickingMode = PickingMode.Ignore };
            label.AddToClassList(styleClass);
            return label;
        }

        private static VisualElement Part(string styleClass)
        {
            var part = new VisualElement { pickingMode = PickingMode.Ignore };
            part.AddToClassList(styleClass);
            return part;
        }
    }
}
