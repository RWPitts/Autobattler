using System;
using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The panel of the merchant and of an elite reward: three units on offer as cards you can hover (the inspector shows
    /// the unit) and press (buy, or take), your army under them, and Leave (or Skip). At a reward, taking a unit that
    /// completes a merge asks first. A refused unit shows its reason.
    /// </summary>
    public sealed class OfferPanel
    {
        private readonly VisualElement panel;
        private readonly Label title;
        private readonly Label subtitle;
        private readonly Button leave;
        private readonly List<OfferCard> cards = new List<OfferCard>();
        private readonly ArmyStrip army;
        private readonly UnitInspector inspector;
        private readonly ConfirmDialog confirm;
        private readonly Toast toast;
        private readonly StopFeedback feedback;
        private readonly Action<float> hold;
        private readonly Color tint;
        private RunState run;
        private UnitCatalogAsset catalog;
        private PrepState boundPrep;
        private Slot? lastSlot;

        /// <param name="hold">Asks the screen to wait this many seconds before it moves on from the next change, so the feedback can be seen.</param>
        public OfferPanel(VisualElement root, UnitInspector inspector, ConfirmDialog confirm, Toast toast, StopFeedback feedback, Action<float> hold, Color tint)
        {
            panel = root.Q("offer-panel");
            title = panel.Q<Label>("offer-title");
            subtitle = panel.Q<Label>("offer-subtitle");
            leave = panel.Q<Button>("offer-leave");
            army = new ArmyStrip(panel.Q("army-strip"), panel.Q<Label>("army-title"));
            this.inspector = inspector;
            this.confirm = confirm;
            this.toast = toast;
            this.feedback = feedback;
            this.hold = hold;
            this.tint = tint;

            VisualElement cardRow = panel.Q("offer-cards");
            for (int i = 0; i < RunRules.OFFER_SIZE; i++)
            {
                int index = i;
                var card = new OfferCard(() => Choose(index), isOver => Hover(index, isOver));
                cards.Add(card);
                cardRow.Add(card.Element);
            }

            leave.clicked += Leave;
        }

        /// <summary>Shows the offers of the run's merchant or elite reward (the run is at one of them), and redraws them when called again.</summary>
        public void Show(RunState currentRun, UnitCatalogAsset unitCatalog)
        {
            run = currentRun;
            catalog = unitCatalog;
            Watch(run.Prep);
            bool isReward = run.Phase == RunPhase.EliteReward;
            title.text = GameText.Get(isReward ? "reward.title" : "merchant.title");
            subtitle.text = GameText.Get(isReward ? "reward.subtitle" : "merchant.subtitle");
            leave.text = GameText.Get(isReward ? "reward.skip" : "merchant.leave");
            string actionText = GameText.Get(isReward ? "reward.take" : "merchant.buy");

            for (int i = 0; i < cards.Count; i++)
            {
                UnitOffer offer = i < run.Offers.Count ? run.Offers[i] : null;
                if (offer == null)
                {
                    cards[i].ShowTaken();
                    continue;
                }

                int mergeStar = run.MergeStarIfTaken(i);
                bool isBlocked = mergeStar == 0 && !run.Prep.Roster.HasFreeBenchSlot;
                cards[i].Show(catalog.Get(offer.Entry.Id), offer, tint, mergeStar, actionText, isBlocked, run.Prep.Gold < offer.Price);
            }

            army.Show(run.Prep, catalog, tint);
            inspector.Show(null);
            panel.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            panel.style.display = DisplayStyle.None;
            inspector.Show(null);
        }

        private void Hover(int index, bool isOver)
        {
            UnitOffer offer = run != null && index < run.Offers.Count ? run.Offers[index] : null;
            if (!isOver || offer == null)
            {
                inspector.Show(null);
                return;
            }

            inspector.Show(InspectorSubject.Offer(catalog.Get(offer.Entry.Id), offer, tint, run.MergeStarIfTaken(index)));
        }

        private void Choose(int index)
        {
            if (run == null || index >= run.Offers.Count || run.Offers[index] == null)
            {
                return;
            }

            int mergeStar = run.MergeStarIfTaken(index);
            if (run.Phase == RunPhase.EliteReward && mergeStar > 0)
            {
                confirm.Ask(GameText.Format("reward.merge_confirm", mergeStar), GameText.Get("reward.merge_confirm.yes"), () => Take(index, mergeStar));
                return;
            }

            Take(index, mergeStar);
        }

        private void Take(int index, int mergeStar)
        {
            Rect cardArea = cards[index].Element.worldBound;
            bool isPaid = run.Offers[index].Price > 0;
            bool closesPanel = run.Phase == RunPhase.EliteReward;
            lastSlot = null;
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
            army.Show(run.Prep, catalog, tint);
            feedback.UnitTaken(cardArea, isPaid, lastSlot.HasValue ? army.ElementOf(lastSlot.Value) : null, mergeStar);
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

        /// <summary>Remembers where the last unit taken in landed (its bench slot, or the slot a merge produced), to pop it.</summary>
        private void Watch(PrepState prep)
        {
            if (boundPrep == prep)
            {
                return;
            }

            if (boundPrep != null)
            {
                boundPrep.OnUnitBought -= HandleUnitBought;
                boundPrep.OnMerged -= HandleMerged;
            }

            boundPrep = prep;
            boundPrep.OnUnitBought += HandleUnitBought;
            boundPrep.OnMerged += HandleMerged;
        }

        private void HandleUnitBought(Slot slot)
        {
            lastSlot = slot;
        }

        private void HandleMerged(MergeInfo merge)
        {
            lastSlot = merge.Target;
        }
    }
}
