using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The prep's gear shop: <see cref="RunRules.GEAR_SHOP_SIZE"/> normal pieces for sale. A bought card stays an empty
    /// slot until the next refresh. The shop refreshes for free after each won fight; a freeze keeps the cards through one
    /// refresh, then clears. <see cref="PrepState"/> owns it and runs every change.
    /// </summary>
    public sealed class GearShop
    {
        private readonly List<GearCatalogEntry> stock;
        private readonly OwnedGear?[] cards = new OwnedGear?[RunRules.GEAR_SHOP_SIZE];

        internal GearShop(GearCatalog catalog)
        {
            stock = catalog.OfKind(GearKind.Normal);
        }

        /// <summary>Whether the cards stay through the next refresh.</summary>
        public bool IsFrozen { get; private set; }

        public int Size => cards.Length;

        /// <summary>The piece on a card, or null for a card already bought (or out of range).</summary>
        public OwnedGear? CardAt(int index)
        {
            return index >= 0 && index < cards.Length ? cards[index] : null;
        }

        internal PrepResult CheckBuy(int index, int gold, GearCatalog catalog)
        {
            if (index < 0 || index >= cards.Length)
            {
                return PrepResult.InvalidCard;
            }

            if (!cards[index].HasValue)
            {
                return PrepResult.EmptyCard;
            }

            return gold < catalog.Find(cards[index].Value).Price ? PrepResult.NotEnoughGold : PrepResult.Ok;
        }

        /// <summary>Takes the piece off a card, leaving it empty.</summary>
        internal OwnedGear TakeAt(int index)
        {
            OwnedGear piece = cards[index].Value;
            cards[index] = null;
            return piece;
        }

        /// <summary>A new set of cards; it clears the freeze.</summary>
        internal void Reroll(SeededRandom random)
        {
            IsFrozen = false;
            Fill(random);
        }

        /// <summary>After a won fight: new cards, unless frozen, which keeps them this once.</summary>
        internal void RefreshAfterWin(SeededRandom random)
        {
            if (IsFrozen)
            {
                IsFrozen = false;
                return;
            }

            Fill(random);
        }

        internal void ToggleFreeze()
        {
            IsFrozen = !IsFrozen;
        }

        /// <summary>Puts back saved cards (null for a bought card) and the freeze.</summary>
        internal void Restore(IReadOnlyList<OwnedGear?> saved, bool frozen)
        {
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i] = saved[i];
            }

            IsFrozen = frozen;
        }

        private void Fill(SeededRandom random)
        {
            List<GearCatalogEntry> picks = RandomPicks.Draw(stock, cards.Length, random);
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i] = i < picks.Count ? picks[i].Owned : (OwnedGear?)null;
            }
        }
    }
}
