using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The units a Dice board check has claimed so far and how many training copies each has. A face is worth claiming
    /// when it is a copy of a board unit below the top rank, a new unit while the board has room, or, on a full board,
    /// a new unit costing more than the cheapest board unit, which it replaces (sold for 0 with its copies).
    /// </summary>
    public sealed class DiceClaims
    {
        private readonly int fightXp;
        private readonly List<CatalogEntry> entries = new List<CatalogEntry>();
        private readonly List<int> copies = new List<int>();
        private readonly List<CatalogEntry> useful = new List<CatalogEntry>();

        public DiceClaims(int fightXp)
        {
            this.fightXp = fightXp;
        }

        /// <summary>The thrown units worth claiming; the list is reused by the next call.</summary>
        public List<CatalogEntry> UsefulFaces(CatalogEntry[] cards, int boardSize)
        {
            useful.Clear();
            foreach (CatalogEntry card in cards)
            {
                if (card != null && IsUseful(card, boardSize))
                {
                    useful.Add(card);
                }
            }

            return useful;
        }

        /// <summary>Claims the card: a copy trains its board unit, and a new unit on a full board replaces the cheapest one.</summary>
        public void Claim(CatalogEntry card, int boardSize)
        {
            int index = entries.IndexOf(card);
            if (index >= 0)
            {
                copies[index]++;
                return;
            }

            if (entries.Count >= boardSize)
            {
                int dropped = CheapestIndex();
                entries.RemoveAt(dropped);
                copies.RemoveAt(dropped);
            }

            entries.Add(card);
            copies.Add(0);
        }

        public BoardUnit[] Board()
        {
            var board = new BoardUnit[entries.Count];
            for (int i = 0; i < board.Length; i++)
            {
                board[i] = BoardUnit.Trained(entries[i], copies[i], fightXp);
            }

            return board;
        }

        private bool IsUseful(CatalogEntry card, int boardSize)
        {
            int index = entries.IndexOf(card);
            if (index >= 0)
            {
                return BoardUnit.Trained(card, copies[index], fightXp).Rank < SimulationRules.MAX_RANK;
            }

            return entries.Count < boardSize || card.Price > entries[CheapestIndex()].Price;
        }

        /// <summary>The cheapest board unit; on a tie the one with the fewest copies, then the earliest claimed.</summary>
        private int CheapestIndex()
        {
            int cheapest = 0;
            for (int i = 1; i < entries.Count; i++)
            {
                bool isCheaper = entries[i].Price < entries[cheapest].Price
                    || (entries[i].Price == entries[cheapest].Price && copies[i] < copies[cheapest]);
                if (isCheaper)
                {
                    cheapest = i;
                }
            }

            return cheapest;
        }
    }
}
