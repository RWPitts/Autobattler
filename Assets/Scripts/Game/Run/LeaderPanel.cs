using System;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The leader pick after New Run: the run's 6 classes and 3 leader cards, no reroll. The Captain then offers 6 units to
    /// start with, and the Banner-Bearer asks for the class of its spare faces, both still on this panel.
    /// Every pick plays its feedback and flies to the top bar.
    /// </summary>
    public sealed class LeaderPanel
    {
        private const string CAPTAIN_PANEL_CLASS = "pick-panel-card--captain";

        private readonly VisualElement panel;
        private readonly VisualElement panelCard;
        private readonly Label title;
        private readonly Label subtitle;
        private readonly VisualElement classRow;
        private readonly VisualElement leaderRow;
        private readonly VisualElement captainRow;
        private readonly PickCard[] leaderCards = new PickCard[RunRules.LEADER_OFFERS];
        private readonly CaptainCard[] captainCards = new CaptainCard[RunRules.ROTATION_CLASS_COUNT];
        private readonly ClassPicker bannerClass;
        private readonly RunPicksBar picks;
        private readonly StopFeedback feedback;
        private readonly Action<float> hold;
        private readonly Color tint;
        private RunState run;

        /// <param name="picks">The top bar's leader and boon slots, where a pick flies to.</param>
        /// <param name="hold">Asks the screen to wait this many seconds before it moves on from the next change, so the feedback can be seen.</param>
        public LeaderPanel(VisualElement root, StopFeedback feedback, Action<float> hold, Color tint, RunPicksBar picks)
        {
            panel = root.Q("leader-panel");
            panelCard = panel.Q(className: "pick-panel-card");
            title = panel.Q<Label>("leader-title");
            subtitle = panel.Q<Label>("leader-subtitle");
            classRow = panel.Q("leader-classes");
            leaderRow = panel.Q("leader-cards");
            captainRow = panel.Q("captain-cards");
            this.feedback = feedback;
            this.hold = hold;
            this.tint = tint;
            this.picks = picks;
            for (int i = 0; i < leaderCards.Length; i++)
            {
                int index = i;
                leaderCards[i] = new PickCard(() => ChooseLeader(index));
                leaderRow.Add(leaderCards[i].Element);
            }

            for (int i = 0; i < captainCards.Length; i++)
            {
                int index = i;
                captainCards[i] = new CaptainCard(() => ChooseUnit(index));
                captainRow.Add(captainCards[i].Element);
            }

            bannerClass = new ClassPicker(panel.Q("banner-class-view"), feedback, hold);
        }

        /// <summary>Shows the step of the leader pick the run is at: the leaders, the Captain's units or the Banner-Bearer's class.</summary>
        public void Show(RunState currentRun, UnitCatalogAsset catalog)
        {
            run = currentRun;
            bool isLeaderStep = run.LeaderOffers.Count > 0;
            bool isCaptainStep = !isLeaderStep && run.CaptainOffers.Count > 0;
            bool isBannerStep = !isLeaderStep && !isCaptainStep && run.IsBannerFacesPending;
            SetShown(classRow, isLeaderStep);
            SetShown(leaderRow, isLeaderStep);
            SetShown(captainRow, isCaptainStep);
            panelCard.EnableInClassList(CAPTAIN_PANEL_CLASS, isCaptainStep);
            if (isLeaderStep)
            {
                title.text = GameText.Get("leader.pick_title");
                subtitle.text = GameText.Get("leader.pick_subtitle");
                ShowClasses();
                ShowLeaders();
            }
            else if (isCaptainStep)
            {
                title.text = GameText.Get("leader.captain_title");
                subtitle.text = GameText.Format("leader.captain_subtitle", RunRules.CAPTAIN_UNIT_RANK);
                ShowCaptainUnits(catalog);
            }
            else if (isBannerStep)
            {
                title.text = GameText.Get("leader.banner_title");
                subtitle.text = GameText.Format("leader.banner_subtitle", RunRules.BANNER_FACES);
            }

            if (isBannerStep)
            {
                bannerClass.Show(run, FaceKind.Class, RunRules.BANNER_FACES, run.BannerFaces, null, PulseLeader);
            }
            else
            {
                bannerClass.Hide();
            }

            panel.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            bannerClass.Hide();
            panel.style.display = DisplayStyle.None;
        }

        /// <summary>The Banner-Bearer's faces are taken: its portrait in the top bar swells.</summary>
        private void PulseLeader()
        {
            feedback.LeaderPulsed(picks.LeaderSlot);
        }

        private static void SetShown(VisualElement element, bool isShown)
        {
            element.style.display = isShown ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void ShowClasses()
        {
            classRow.Clear();
            foreach (UnitClass unitClass in run.Prep.Classes)
            {
                var chip = new VisualElement { pickingMode = PickingMode.Ignore };
                chip.AddToClassList("carve-class");
                chip.AddToClassList("leader-class");
                var band = new VisualElement { pickingMode = PickingMode.Ignore };
                band.AddToClassList("class-band");
                chip.Add(band);
                var name = new Label(ClassText.NameOf(unitClass)) { pickingMode = PickingMode.Ignore };
                name.AddToClassList("carve-class-name");
                chip.Add(name);
                ClassBand.Show(chip, unitClass);
                classRow.Add(chip);
            }
        }

        private void ShowLeaders()
        {
            for (int i = 0; i < leaderCards.Length; i++)
            {
                if (i >= run.LeaderOffers.Count)
                {
                    leaderCards[i].Hide();
                    continue;
                }

                LeaderKind leader = run.LeaderOffers[i];
                leaderCards[i].Show(RunPickText.ArtClassOf(leader), RunPickText.NameOf(leader), RunPickText.LineOf(leader));
            }
        }

        private void ShowCaptainUnits(UnitCatalogAsset catalog)
        {
            for (int i = 0; i < captainCards.Length; i++)
            {
                if (i >= run.CaptainOffers.Count)
                {
                    captainCards[i].Hide();
                    continue;
                }

                CatalogEntry unit = run.CaptainOffers[i];
                captainCards[i].Show(unit, catalog.Get(unit.Id), tint);
            }
        }

        private void ChooseLeader(int index)
        {
            if (run == null)
            {
                return;
            }

            PickCard card = leaderCards[index];
            hold(feedback.HoldSeconds);
            if (run.ChooseLeader(index) != RunResult.Ok)
            {
                feedback.Refused(card.Element);
                return;
            }

            feedback.PickTaken(card.Element, card.Art, card.ArtClass, picks.LeaderSlot);
        }

        private void ChooseUnit(int index)
        {
            if (run == null)
            {
                return;
            }

            CaptainCard card = captainCards[index];
            hold(feedback.HoldSeconds);
            if (run.ChooseCaptainUnit(index) != RunResult.Ok)
            {
                feedback.Refused(card.Element);
                return;
            }

            feedback.CaptainUnitTaken(card.Element, card.Portrait, card.Sprite, card.Tint, picks.LeaderSlot);
        }
    }
}
