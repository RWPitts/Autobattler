using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The promotion choice (Prep.uxml's promotion-popup) for the unit's next open pick: its 2 branches, the 1 or 2
    /// upgrades of its branch, or its class's 2 capstones, as cards (only the options with data). A card click makes
    /// that option its own for good. Later closes it, and the backdrop does nothing, so a stray click can't pick a path.
    /// </summary>
    public sealed class PromotionPopup
    {
        private static readonly PickOption[] OPTIONS = { PickOption.First, PickOption.Second };

        private readonly BattleFlow loop;
        private readonly PrepCommands commands;
        private readonly VisualElement popup;
        private readonly Label title;
        private readonly Label subtitle;
        private readonly CardElements[] cards = new CardElements[OPTIONS.Length];
        private Slot slot;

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

            for (int i = 0; i < OPTIONS.Length; i++)
            {
                PickOption option = OPTIONS[i];
                cards[i] = new CardElements(popup.Q<Button>("promotion-card-" + i));
                cards[i].Button.clicked += () => commands.Promote(slot, option);
            }

            Close();
        }

        public bool IsOpen { get; private set; }

        /// <summary>Opens the choice for the unit in <paramref name="unitSlot"/>; does nothing when that unit has no pick open, or only an Ascension (no cards for it yet).</summary>
        public void Open(Slot unitSlot)
        {
            OwnedUnit unit = loop.State.Roster.Get(unitSlot);
            PromotionPick pick = unit?.NextPick ?? PromotionPick.None;
            if (pick == PromotionPick.None || pick == PromotionPick.Ascension)
            {
                return;
            }

            slot = unitSlot;
            UnitAsset asset = loop.Catalog.Get(unit.Entry.Id);
            (string titleKey, string subtitleKey) = TextKeysOf(pick);
            title.text = GameText.Get(titleKey);
            subtitle.text = GameText.Format(subtitleKey, GameText.Get(asset.ToDefinition(unit.Form).Name), unit.Rank);
            for (int i = 0; i < OPTIONS.Length; i++)
            {
                bool hasData = unit.Entry.Options.Has(pick, unit.Branch, OPTIONS[i]);
                cards[i].Button.style.display = hasData ? DisplayStyle.Flex : DisplayStyle.None;
                if (hasData)
                {
                    cards[i].Show(CardOf(pick, asset, unit, OPTIONS[i]));
                }
            }

            popup.style.display = DisplayStyle.Flex;
            IsOpen = true;
        }

        public void Close()
        {
            popup.style.display = DisplayStyle.None;
            IsOpen = false;
        }

        /// <summary>The text keys of the popup's title and subtitle for a pick.</summary>
        private static (string Title, string Subtitle) TextKeysOf(PromotionPick pick)
        {
            switch (pick)
            {
                case PromotionPick.Upgrade: return ("promotion.ui.upgrade_title", "promotion.ui.upgrade_subtitle");
                case PromotionPick.Capstone: return ("promotion.ui.capstone_title", "promotion.ui.capstone_subtitle");
                default: return ("promotion.ui.title", "promotion.ui.subtitle");
            }
        }

        private PromotionCard CardOf(PromotionPick pick, UnitAsset asset, OwnedUnit unit, PickOption option)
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
