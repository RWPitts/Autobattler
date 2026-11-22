using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The shop's three cards. A bought card leaves its slot empty (null) until the next refresh. A frozen shop keeps
    /// its cards, empty slots included, through the next refresh and then unfreezes.
    /// </summary>
    public sealed class Shop
    {
        private readonly ShopRoller roller;
        private readonly SeededRandom random;
        private readonly CatalogEntry[] cards = new CatalogEntry[RunRules.SHOP_SIZE];

        internal Shop(ShopRoller roller, SeededRandom random)
        {
            this.roller = roller;
            this.random = random;
        }

        public bool IsFrozen { get; private set; }

        /// <summary>The unit on a card (0 to 2), or null when that card was bought.</summary>
        public CatalogEntry CardAt(int index)
        {
            return cards[index];
        }

        /// <summary>Sets the cards (null for a bought one) and the freeze straight from a save.</summary>
        internal void Restore(CatalogEntry[] savedCards, bool frozen)
        {
            savedCards.CopyTo(cards, 0);
            IsFrozen = frozen;
        }

        /// <summary>The free refresh after a fight: new cards, unless the shop is frozen (it then just unfreezes).</summary>
        internal void Refresh(int partyLevel)
        {
            if (IsFrozen)
            {
                IsFrozen = false;
                return;
            }

            for (int i = 0; i < cards.Length; i++)
            {
                cards[i] = roller.Roll(partyLevel, random);
            }
        }

        /// <summary>New cards whether or not the shop was frozen; it clears the freeze.</summary>
        internal void Reroll(int partyLevel)
        {
            IsFrozen = false;
            Refresh(partyLevel);
        }

        internal void ToggleFreeze()
        {
            IsFrozen = !IsFrozen;
        }

        internal void TakeCard(int index)
        {
            cards[index] = null;
        }
    }
}
