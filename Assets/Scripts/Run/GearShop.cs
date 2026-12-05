using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The prep's gear shop: normal pieces for sale, <see cref="RunBonuses.GearShopSize"/> cards. A bought card stays an
    /// empty slot until the next refresh. The shop refreshes for free after each won fight; a freeze keeps the cards
    /// through one refresh, then clears. With Masterwork Stock a card may be the Masterwork version of its piece, at the
    /// normal price. <see cref="PrepState"/> owns it and runs every change.
    /// </summary>
    public sealed class GearShop
    {
        private readonly GearCatalog catalog;
        private readonly RunBonuses bonuses;
        private readonly List<GearCatalogEntry> stock;
        private OwnedGear?[] cards;

        internal GearShop(GearCatalog catalog, RunBonuses bonuses)
        {
            this.catalog = catalog;
            this.bonuses = bonuses;
            stock = catalog.OfKind(GearKind.Normal);
            cards = new OwnedGear?[bonuses.GearShopSize];
        }

        /// <summary>Whether the cards stay through the next refresh.</summary>
        public bool IsFrozen { get; private set; }

        public int Size => cards.Length;

        /// <summary>The piece on a card, or null for a card already bought (or out of range).</summary>
        public OwnedGear? CardAt(int index)
        {
            return index >= 0 && index < cards.Length ? cards[index] : null;
        }

        /// <summary>What a card costs: its normal piece's price, also for a Masterwork card from Masterwork Stock. 0 for an empty card.</summary>
        public int PriceAt(int index)
        {
            OwnedGear? card = CardAt(index);
            return card.HasValue ? catalog.Find(new OwnedGear(card.Value.Id)).Price : 0;
        }

        internal PrepResult CheckBuy(int index, int gold)
        {
            if (index < 0 || index >= cards.Length)
            {
                return PrepResult.InvalidCard;
            }

            if (!cards[index].HasValue)
            {
                return PrepResult.EmptyCard;
            }

            return gold < PriceAt(index) ? PrepResult.NotEnoughGold : PrepResult.Ok;
        }

        /// <summary>Takes the piece off a card, leaving it empty.</summary>
        internal OwnedGear TakeAt(int index)
        {
            OwnedGear piece = cards[index].Value;
            cards[index] = null;
            return piece;
        }

        /// <summary>A new set of cards, as many as the run's shop size now is; it clears the freeze.</summary>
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

        /// <summary>Puts back saved cards (null for a bought card) and the freeze; there must be <see cref="Size"/> of them.</summary>
        internal void Restore(IReadOnlyList<OwnedGear?> saved, bool frozen)
        {
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i] = saved[i];
            }

            IsFrozen = frozen;
        }

        /// <summary>Whether a piece can be on a card: a normal piece of the catalog, or the Masterwork version of one.</summary>
        internal bool CanStock(OwnedGear piece)
        {
            GearCatalogEntry normal = piece.IsCombined ? null : catalog.Find(new OwnedGear(piece.Id));
            return normal != null && normal.Kind == GearKind.Normal && catalog.Find(piece) != null;
        }

        private void Fill(SeededRandom random)
        {
            cards = new OwnedGear?[bonuses.GearShopSize];
            List<GearCatalogEntry> picks = RandomPicks.Draw(stock, cards.Length, random);
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i] = i < picks.Count ? Stocked(picks[i], random) : (OwnedGear?)null;
            }
        }

        /// <summary>The piece a card shows: the normal piece, or with Masterwork Stock sometimes its Masterwork version (a random number is drawn only with the boon).</summary>
        private OwnedGear Stocked(GearCatalogEntry normal, SeededRandom random)
        {
            int chance = bonuses.MasterworkStockPercent;
            if (chance <= 0 || random.NextInt(RunRules.PERCENT) >= chance)
            {
                return normal.Owned;
            }

            var masterwork = new OwnedGear(normal.Id, true);
            return catalog.Find(masterwork) != null ? masterwork : normal.Owned;
        }
    }
}
