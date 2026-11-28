using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The promotion choice (Prep.uxml's promotion-popup): a unit that reached the promotion rank shows its 2 branches
    /// as cards, and a card click makes that branch its own for good. Later closes it, and the backdrop does nothing,
    /// so a stray click can't pick a path.
    /// </summary>
    public sealed class PromotionPopup
    {
        private const int CARD_COUNT = 2;

        private readonly BattleFlow loop;
        private readonly PrepCommands commands;
        private readonly VisualElement popup;
        private readonly Label subtitle;
        private readonly CardElements[] cards = new CardElements[CARD_COUNT];
        private Slot slot;

        /// <param name="documentRoot">The root of the prep document: the popup covers the whole screen, the inspector included.</param>
        public PromotionPopup(VisualElement documentRoot, BattleFlow loop, PrepCommands commands)
        {
            this.loop = loop;
            this.commands = commands;
            popup = documentRoot.Q("promotion-popup");
            popup.Q<Label>("promotion-title").text = GameText.Get("promotion.ui.title");
            subtitle = popup.Q<Label>("promotion-subtitle");

            Button later = popup.Q<Button>("promotion-later");
            later.text = GameText.Get("promotion.ui.later");
            later.clicked += Close;

            for (int i = 0; i < CARD_COUNT; i++)
            {
                PromotionBranch branch = i == 0 ? PromotionBranch.First : PromotionBranch.Second;
                cards[i] = new CardElements(popup.Q<Button>("promotion-card-" + i));
                cards[i].Button.clicked += () => commands.Promote(slot, branch);
            }

            Close();
        }

        public bool IsOpen { get; private set; }

        /// <summary>Opens the choice for the unit in <paramref name="unitSlot"/>; does nothing when that unit may not pick its branch.</summary>
        public void Open(Slot unitSlot)
        {
            OwnedUnit unit = loop.State.Roster.Get(unitSlot);
            if (unit == null || !unit.CanPromote)
            {
                return;
            }

            slot = unitSlot;
            UnitAsset asset = loop.Catalog.Get(unit.Entry.Id);
            subtitle.text = GameText.Format("promotion.ui.subtitle", GameText.Get(asset.ToDefinition(unit.Form).Name), unit.Rank);
            cards[0].Show(PromotionCards.For(asset, PromotionBranch.First, unit.Rank, GameText.Get));
            cards[1].Show(PromotionCards.For(asset, PromotionBranch.Second, unit.Rank, GameText.Get));
            popup.style.display = DisplayStyle.Flex;
            IsOpen = true;
        }

        public void Close()
        {
            popup.style.display = DisplayStyle.None;
            IsOpen = false;
        }

        /// <summary>One branch card: its move name, its line at the unit's rank, and the hint tag (hidden when empty).</summary>
        private readonly struct CardElements
        {
            private readonly Label name;
            private readonly Label line;
            private readonly Label hint;

            public CardElements(Button button)
            {
                Button = button;
                name = button.Q<Label>("promotion-card-name");
                line = button.Q<Label>("promotion-card-line");
                hint = button.Q<Label>("promotion-card-hint");
            }

            public Button Button { get; }

            public void Show(PromotionCard card)
            {
                name.text = card.Name;
                line.text = card.Line;
                hint.text = card.Hint;
                hint.style.display = string.IsNullOrEmpty(card.Hint) ? DisplayStyle.None : DisplayStyle.Flex;
            }
        }
    }
}
