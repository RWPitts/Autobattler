using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The promotion choice (Prep.uxml's promotion-popup) for the unit's next open pick: its 2 branches, the 1 or 2
    /// upgrades of its branch, its class's 2 capstones, or at Ascension the 1 to 5 class rules that work on it, as cards
    /// (only the options with data). A card click makes that option its own for good. Later closes it, and the backdrop
    /// does nothing, so a stray click can't pick a path.
    /// </summary>
    public sealed class PromotionPopup
    {
        private const int CARD_COUNT = 5;
        private const string WIDE_PANEL_CLASS = "promotion-panel--wide";
        private const string WRAP_CARDS_CLASS = "promotion-cards--wrap";
        private static readonly PickOption[] OPTIONS = { PickOption.First, PickOption.Second };

        private readonly BattleFlow loop;
        private readonly PrepCommands commands;
        private readonly VisualElement popup;
        private readonly Label title;
        private readonly Label subtitle;
        private readonly VisualElement panel;
        private readonly VisualElement cardHolder;
        private readonly CardElements[] cards = new CardElements[CARD_COUNT];
        private Slot slot;
        private PromotionPick pick;
        private IReadOnlyList<UnitClass> ascensionChoices;

        /// <param name="documentRoot">The root of the prep document: the popup covers the whole screen, the inspector included.</param>
        public PromotionPopup(VisualElement documentRoot, BattleFlow loop, PrepCommands commands)
        {
            this.loop = loop;
            this.commands = commands;
            popup = documentRoot.Q("promotion-popup");
            title = popup.Q<Label>("promotion-title");
            subtitle = popup.Q<Label>("promotion-subtitle");

            Button later = popup.Q<Button>("promotion-later");
            later.text = GameText.Get("promotion.ui.later");
            later.clicked += Close;

            panel = popup.Q(className: "promotion-panel");
            cardHolder = popup.Q(className: "promotion-cards");
            for (int i = 0; i < CARD_COUNT; i++)
            {
                int index = i;
                cards[i] = new CardElements(popup.Q<Button>("promotion-card-" + i));
                cards[i].Button.clicked += () => Choose(index);
            }

            Close();
        }

        public bool IsOpen { get; private set; }

        /// <summary>Opens the choice for the unit in <paramref name="unitSlot"/>; does nothing when that unit has no pick open.</summary>
        public void Open(Slot unitSlot)
        {
            OwnedUnit unit = loop.State.Roster.Get(unitSlot);
            PromotionPick next = unit?.NextPick ?? PromotionPick.None;
            if (next == PromotionPick.None)
            {
                return;
            }

            slot = unitSlot;
            pick = next;
            UnitAsset asset = loop.Catalog.Get(unit.Entry.Id);
            (string titleKey, string subtitleKey) = TextKeysOf(pick);
            title.text = GameText.Get(titleKey);
            subtitle.text = GameText.Format(subtitleKey, GameText.Get(asset.ToDefinition(unit.Form).Name), unit.Rank);
            if (pick == PromotionPick.Ascension)
            {
                ShowRules();
            }
            else
            {
                ShowOptions(asset, unit);
            }

            popup.style.display = DisplayStyle.Flex;
            IsOpen = true;
        }

        public void Close()
        {
            popup.style.display = DisplayStyle.None;
            IsOpen = false;
        }

        /// <summary>The 2 options of a branch, upgrade or capstone pick.</summary>
        private void ShowOptions(UnitAsset asset, OwnedUnit unit)
        {
            SetWrapped(false);
            for (int i = 0; i < CARD_COUNT; i++)
            {
                bool hasData = i < OPTIONS.Length && unit.Entry.Options.Has(pick, unit.Branch, OPTIONS[i]);
                cards[i].Button.style.display = hasData ? DisplayStyle.Flex : DisplayStyle.None;
                if (hasData)
                {
                    cards[i].Show(CardOf(asset, unit, OPTIONS[i]));
                }
            }
        }

        /// <summary>One card for each class rule Ascension offers the unit; more than 2 wrap into rows on a wider panel.</summary>
        private void ShowRules()
        {
            ascensionChoices = loop.State.AscensionChoices(slot);
            SetWrapped(ascensionChoices.Count > OPTIONS.Length);
            for (int i = 0; i < CARD_COUNT; i++)
            {
                bool isOffered = i < ascensionChoices.Count;
                cards[i].Button.style.display = isOffered ? DisplayStyle.Flex : DisplayStyle.None;
                if (isOffered)
                {
                    cards[i].Show(PromotionCards.ForRule(ascensionChoices[i], GameText.Get));
                }
            }
        }

        private void SetWrapped(bool isWrapped)
        {
            panel.EnableInClassList(WIDE_PANEL_CLASS, isWrapped);
            cardHolder.EnableInClassList(WRAP_CARDS_CLASS, isWrapped);
        }

        private void Choose(int card)
        {
            if (pick == PromotionPick.Ascension)
            {
                commands.Ascend(slot, ascensionChoices[card]);
            }
            else
            {
                commands.Promote(slot, OPTIONS[card]);
            }
        }

        /// <summary>The text keys of the popup's title and subtitle for a pick.</summary>
        private static (string Title, string Subtitle) TextKeysOf(PromotionPick pick)
        {
            switch (pick)
            {
                case PromotionPick.Upgrade: return ("promotion.ui.upgrade_title", "promotion.ui.upgrade_subtitle");
                case PromotionPick.Capstone: return ("promotion.ui.capstone_title", "promotion.ui.capstone_subtitle");
                case PromotionPick.Ascension: return ("promotion.ui.ascension_title", "promotion.ui.ascension_subtitle");
                default: return ("promotion.ui.title", "promotion.ui.subtitle");
            }
        }

        private PromotionCard CardOf(UnitAsset asset, OwnedUnit unit, PickOption option)
        {
            switch (pick)
            {
                case PromotionPick.Upgrade:
                    return PromotionCards.ForUpgrade(asset, unit.Branch, option, unit.Rank, GameText.Get);
                case PromotionPick.Capstone:
                    return PromotionCards.ForCapstone(loop.Catalog.Capstones.Get(asset.UnitClass, option), option, GameText.Get);
                default:
                    return PromotionCards.ForBranch(asset, option, unit.Rank, GameText.Get);
            }
        }

        /// <summary>One option card: its name, its line, and the hint tag (hidden when empty).</summary>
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
