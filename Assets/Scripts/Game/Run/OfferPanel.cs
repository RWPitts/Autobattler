using System;
using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The panel of the merchant and of an elite reward: the gear on offer as cards you press (buy, or take; the piece goes
    /// to the Armory), then the earned face cards (pressing one adds its face to the spare faces; a Gilded card first asks
    /// for its class), your army under them, and Leave (or Skip). A refused card shows its reason.
    /// </summary>
    public sealed class OfferPanel
    {
        private readonly VisualElement panel;
        private readonly Label title;
        private readonly Label subtitle;
        private readonly Button leave;
        private readonly List<OfferCard> cards = new List<OfferCard>();
        private readonly List<FaceOfferCard> faceCards = new List<FaceOfferCard>();
        private readonly ArmyStrip army;
        private readonly Toast toast;
        private readonly StopFeedback feedback;
        private readonly Action<float> hold;
        private readonly Color tint;
        private readonly FaceClassPanel classPanel;
        private RunState run;
        private UnitCatalogAsset catalog;

        /// <param name="hold">Asks the screen to wait this many seconds before it moves on from the next change, so the feedback can be seen.</param>
        /// <param name="classPanel">Asks for the class of a Gilded card.</param>
        public OfferPanel(VisualElement root, Toast toast, StopFeedback feedback, Action<float> hold, Color tint, GearPictures pictures, FaceClassPanel classPanel)
        {
            this.classPanel = classPanel;
            panel = root.Q("offer-panel");
            title = panel.Q<Label>("offer-title");
            subtitle = panel.Q<Label>("offer-subtitle");
            leave = panel.Q<Button>("offer-leave");
            army = new ArmyStrip(panel.Q("army-strip"), panel.Q<Label>("army-title"));
            this.toast = toast;
            this.feedback = feedback;
            this.hold = hold;
            this.tint = tint;

            VisualElement cardRow = panel.Q("offer-cards");
            int cardCount = Math.Max(RunRules.OFFER_SIZE, RunRules.MERCHANT_MASTERWORK_PIECES + RunRules.MERCHANT_ABILITY_PIECES);
            for (int i = 0; i < cardCount; i++)
            {
                int index = i;
                var card = new OfferCard(() => Choose(index), pictures);
                cards.Add(card);
                cardRow.Add(card.Element);
            }

            int faceCardCount = Math.Max(RunRules.ELITE_FACE_OFFERS, RunRules.MERCHANT_FACE_OFFERS);
            for (int i = 0; i < faceCardCount; i++)
            {
                int index = i;
                var card = new FaceOfferCard(() => TakeFace(index));
                faceCards.Add(card);
                cardRow.Add(card.Element);
            }

            leave.clicked += Leave;
        }

        /// <summary>Shows the offers of the run's merchant or elite reward (the run is at one of them), and redraws them when called again.</summary>
        public void Show(RunState currentRun, UnitCatalogAsset unitCatalog)
        {
            run = currentRun;
            catalog = unitCatalog;
            bool isReward = run.Phase == RunPhase.EliteReward;
            panel.EnableInClassList("offer-panel--reward", isReward);
            title.text = GameText.Get(isReward ? "reward.title" : "merchant.title");
            subtitle.text = GameText.Get(isReward ? "reward.subtitle" : "merchant.subtitle");
            leave.text = GameText.Get(isReward ? "reward.skip" : "merchant.leave");
            string actionText = GameText.Get(isReward ? "reward.take" : "merchant.buy");

            for (int i = 0; i < cards.Count; i++)
            {
                if (i >= run.Offers.Count)
                {
                    cards[i].Hide();
                    continue;
                }

                GearOffer offer = run.Offers[i];
                if (offer == null)
                {
                    cards[i].ShowTaken();
                    continue;
                }

                cards[i].Show(offer, actionText, run.Prep.Gold < offer.Price);
            }

            ShowFaceCards(actionText);
            army.Show(run.Prep, catalog, tint);
            panel.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            panel.style.display = DisplayStyle.None;
        }

        private void ShowFaceCards(string actionText)
        {
            for (int i = 0; i < faceCards.Count; i++)
            {
                if (i >= run.FaceOffers.Count)
                {
                    faceCards[i].Hide();
                    continue;
                }

                FaceOffer offer = run.FaceOffers[i];
                if (offer == null)
                {
                    faceCards[i].ShowTaken();
                    continue;
                }

                faceCards[i].Show(offer, actionText, run.Prep.Gold < offer.Price, run.Prep.Bonuses);
            }
        }

        /// <summary>Takes a face card: its face goes to the spare faces at once, while a Gilded card first opens the pick of its class (once the card has popped). A refusal says why.</summary>
        private void TakeFace(int index)
        {
            if (run == null || index >= run.FaceOffers.Count || run.FaceOffers[index] == null)
            {
                return;
            }

            FaceOffer offer = run.FaceOffers[index];
            VisualElement card = faceCards[index].Element;
            if (run.Prep.Gold < offer.Price)
            {
                toast.Show(RunMessages.For(RunResult.NotEnoughGold));
                feedback.Refused(card);
                return;
            }

            if (offer.Kind == FaceKind.Gilded)
            {
                feedback.PlacerOpening(card);
                card.schedule.Execute(() => OpenGildedClass(index)).StartingIn((long)(feedback.PlacerOpenSeconds * 1000f));
                return;
            }

            if (run.Phase == RunPhase.EliteReward)
            {
                hold(feedback.HoldSeconds);
            }

            RunResult result = run.TakeFaceOffer(index);
            if (result != RunResult.Ok)
            {
                toast.Show(RunMessages.For(result));
                feedback.Refused(card);
                return;
            }

            faceCards[index].ShowTaken();
            feedback.FacesEarned(DieFace.Of(offer.Kind), 1, card, offer.Price > 0);
        }

        /// <summary>The class pick of a Gilded card over the panel; taking it closes both (the run's change redraws), Back only the pick.</summary>
        private void OpenGildedClass(int index)
        {
            RunState current = run;
            classPanel.Show(current, GameText.Get("faces.gilded_card_title"), unitClass => current.TakeFaceOffer(index, unitClass), classPanel.Hide);
        }

        private void Choose(int index)
        {
            if (run == null || index >= run.Offers.Count || run.Offers[index] == null)
            {
                return;
            }

            Take(index);
        }

        private void Take(int index)
        {
            Rect cardArea = cards[index].Element.worldBound;
            bool isPaid = run.Offers[index].Price > 0;
            bool closesPanel = run.Phase == RunPhase.EliteReward;
            if (closesPanel)
            {
                hold(feedback.HoldSeconds);
            }

            RunResult result = run.TakeOffer(index);
            if (result != RunResult.Ok)
            {
                toast.Show(RunMessages.For(result));
                feedback.Refused(cards[index].Element);
                return;
            }

            cards[index].ShowTaken();
            feedback.OfferTaken(cardArea, isPaid);
        }

        private void Leave()
        {
            if (run == null)
            {
                return;
            }

            if (run.Phase == RunPhase.EliteReward)
            {
                run.SkipReward();
            }
            else
            {
                run.LeaveMerchant();
            }
        }
    }
}
