using System;
using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The Gear pick during prep: a claimed Gear pair or triple offers <see cref="RunRules.GEAR_PICK_PIECES"/> pieces, one
    /// to keep. The popup shows while a pick is open (also after a reload), one card per piece with the gear tooltip on
    /// hover; pressing a card takes that piece into the Armory. It has no close: a piece must be picked. Its panel pops in
    /// as it opens; once a piece is picked it stays open while the pick plays out (<see cref="PrepFeedback.GearPicked"/>).
    /// </summary>
    public sealed class GearPickPopup
    {
        private readonly BattleFlow loop;
        private readonly VisualElement popup;
        private readonly VisualElement panel;
        private readonly GearPictures pictures;
        private readonly GearTooltip tooltip;
        private readonly Toast toast;
        private readonly PrepFeedback feedback;
        private readonly Card[] cards = new Card[RunRules.GEAR_PICK_PIECES];
        private bool isClosing;

        /// <param name="documentRoot">The root of the prep document: the popup covers the whole screen.</param>
        public GearPickPopup(VisualElement documentRoot, BattleFlow loop, GearPictures pictures, GearTooltip tooltip, Toast toast, PrepFeedback feedback)
        {
            this.loop = loop;
            this.pictures = pictures;
            this.tooltip = tooltip;
            this.toast = toast;
            this.feedback = feedback;
            popup = documentRoot.Q("gear-pick-popup");
            panel = popup.Q(className: "gear-pick-panel");
            popup.Q<Label>("gear-pick-title").text = GameText.Get("gear_pick.title");
            popup.Q<Label>("gear-pick-subtitle").text = GameText.Get("gear_pick.subtitle");
            VisualElement row = popup.Q("gear-pick-cards");
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i] = new Card(row, i, Choose, ShowTooltip, tooltip.Hide);
            }

            Hide();
        }

        public bool IsOpen { get; private set; }

        /// <summary>Shows the popup while prep has an open Gear pick, and hides it otherwise.</summary>
        public void Refresh()
        {
            if (isClosing)
            {
                return;
            }

            IReadOnlyList<OwnedGear> pick = loop.State.GearPick;
            if (loop.Phase != BattlePhase.Prep || pick.Count == 0)
            {
                Hide();
                return;
            }

            for (int i = 0; i < cards.Length; i++)
            {
                if (i < pick.Count)
                {
                    cards[i].Show(pick[i], loop.State.Gear, pictures);
                }
                else
                {
                    cards[i].Hide();
                }
            }

            if (!IsOpen)
            {
                feedback.GearPickOpened(panel);
            }

            IsOpen = true;
            popup.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            if (IsOpen)
            {
                tooltip.Hide();
            }

            IsOpen = false;
            isClosing = false;
            popup.style.display = DisplayStyle.None;
            popup.style.opacity = StyleKeyword.Null;
            foreach (Card card in cards)
            {
                card.ResetLook();
            }
        }

        private void ShowTooltip(int index)
        {
            IReadOnlyList<OwnedGear> pick = loop.State.GearPick;
            if (index < pick.Count)
            {
                tooltip.Show(pick[index], cards[index].Element.worldBound);
            }
        }

        /// <summary>Takes a piece; the popup stays while the pick plays out, then hides (or shows the next pick, if any).</summary>
        private void Choose(int index)
        {
            if (isClosing)
            {
                return;
            }

            tooltip.Hide();
            IReadOnlyList<OwnedGear> pick = loop.State.GearPick;
            if (index >= pick.Count)
            {
                return;
            }

            OwnedGear piece = pick[index];
            Vector2 from = cards[index].PictureCenter;
            isClosing = true;
            PrepResult result = loop.State.ChooseGearPick(index);
            if (result != PrepResult.Ok)
            {
                isClosing = false;
                toast.Show(GameText.Get("prep.error.invalid"));
                feedback.Refused(cards[index].Element);
                return;
            }

            var others = new List<VisualElement>();
            for (int i = 0; i < cards.Length; i++)
            {
                if (i != index)
                {
                    others.Add(cards[i].Element);
                }
            }

            feedback.GearPicked(popup, cards[index].Element, others, piece, from, Closed);
        }

        private void Closed()
        {
            isClosing = false;
            Hide();
            Refresh();
        }

        /// <summary>One piece of the pick: its picture, name and lines, built from the gear shop's card look.</summary>
        private sealed class Card
        {
            private readonly VisualElement picture;
            private readonly Label name;
            private readonly VisualElement lines;

            public Card(VisualElement row, int index, Action<int> chosen, Action<int> hovered, Action left)
            {
                Element = new Button(() => chosen(index));
                Element.AddToClassList("gear-card");
                Element.AddToClassList("gear-pick-card");
                Element.RegisterCallback<PointerEnterEvent>(_ => hovered(index));
                Element.RegisterCallback<PointerLeaveEvent>(_ => left());
                var top = Part("gear-card__top");
                picture = Part("gear-card__picture");
                top.Add(picture);
                Element.Add(top);
                name = new Label { pickingMode = PickingMode.Ignore };
                name.AddToClassList("gear-card__name");
                Element.Add(name);
                lines = Part("gear-card__lines");
                Element.Add(lines);
                row.Add(Element);
            }

            public Button Element { get; }

            /// <summary>The middle of the piece's picture on the panel, where its flight to the Armory starts.</summary>
            public Vector2 PictureCenter => picture.worldBound.center;

            /// <summary>Takes off the glow and fade of a pick.</summary>
            public void ResetLook()
            {
                Element.style.opacity = StyleKeyword.Null;
                Element.style.borderTopColor = Element.style.borderBottomColor = Element.style.borderLeftColor = Element.style.borderRightColor = StyleKeyword.Null;
            }

            public void Show(OwnedGear piece, GearCatalog catalog, GearPictures pictures)
            {
                Element.style.display = DisplayStyle.Flex;
                GearCatalogEntry entry = catalog.Find(piece);
                pictures.Show(picture, piece);
                name.text = entry != null ? GearText.Name(entry) : string.Empty;
                if (entry != null)
                {
                    GearLineList.Fill(lines, GearText.Lines(entry.Piece));
                }
            }

            public void Hide()
            {
                Element.style.display = DisplayStyle.None;
            }

            private static VisualElement Part(string styleClass)
            {
                var part = new VisualElement { pickingMode = PickingMode.Ignore };
                part.AddToClassList(styleClass);
                return part;
            }
        }
    }
}
