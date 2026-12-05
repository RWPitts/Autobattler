using System;
using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The boon pick on the map: 3 boon cards and one free Reroll (shown greyed once used), no skip. A picked boon plays its
    /// feedback and flies to its slot in the top bar.
    /// </summary>
    public sealed class BoonPanel
    {
        private readonly VisualElement panel;
        private readonly Label subtitle;
        private readonly Button reroll;
        private readonly PickCard[] cards = new PickCard[RunRules.BOON_OFFERS];
        private readonly List<VisualElement> cardElements = new List<VisualElement>(RunRules.BOON_OFFERS);
        private readonly RunPicksBar picks;
        private readonly StopFeedback feedback;
        private readonly Action<float> hold;
        private RunState run;

        /// <param name="picks">The top bar's leader and boon slots, where a pick flies to.</param>
        /// <param name="hold">Asks the screen to wait this many seconds before it moves on from the next change, so the feedback can be seen.</param>
        public BoonPanel(VisualElement root, StopFeedback feedback, Action<float> hold, RunPicksBar picks)
        {
            panel = root.Q("boon-panel");
            panel.Q<Label>("boon-title").text = GameText.Get("boon.pick_title");
            subtitle = panel.Q<Label>("boon-subtitle");
            reroll = panel.Q<Button>("boon-reroll");
            reroll.clicked += Reroll;
            this.feedback = feedback;
            this.hold = hold;
            this.picks = picks;
            VisualElement row = panel.Q("boon-cards");
            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                cards[i] = new PickCard(() => Choose(index));
                row.Add(cards[i].Element);
                cardElements.Add(cards[i].Element);
            }
        }

        /// <summary>Shows the run's boon offers, and redraws them when called again (after the reroll).</summary>
        public void Show(RunState currentRun)
        {
            run = currentRun;
            subtitle.text = GameText.Format("boon.pick_subtitle", run.Prep.Bonuses.Boons.Count + 1, RunRules.BOON_PICKS);
            for (int i = 0; i < cards.Length; i++)
            {
                if (i >= run.BoonOffers.Count)
                {
                    cards[i].Hide();
                    continue;
                }

                BoonKind boon = run.BoonOffers[i];
                cards[i].Show(RunPickText.ArtClassOf(boon), RunPickText.NameOf(boon), RunPickText.LineOf(boon));
            }

            reroll.text = GameText.Get(run.CanRerollBoons ? "boon.reroll" : "boon.reroll_used");
            reroll.SetEnabled(run.CanRerollBoons);
            panel.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            panel.style.display = DisplayStyle.None;
        }

        private void Choose(int index)
        {
            if (run == null)
            {
                return;
            }

            PickCard card = cards[index];
            int pick = run.Prep.Bonuses.Boons.Count;
            hold(feedback.HoldSeconds);
            if (run.ChooseBoon(index) != RunResult.Ok)
            {
                feedback.Refused(card.Element);
                return;
            }

            feedback.PickTaken(card.Element, card.Art, card.ArtClass, picks.BoonSlot(pick));
        }

        /// <summary>The free reroll: the run's change redraws the cards with the new boons, then they turn over.</summary>
        private void Reroll()
        {
            if (run == null || run.RerollBoons() != RunResult.Ok)
            {
                feedback.Refused(reroll);
                return;
            }

            feedback.BoonsRerolled(cardElements, reroll);
        }
    }
}
