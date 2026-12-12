using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The units a Dice board check has claimed so far and how many training copies each has. A face is worth claiming
    /// when it is a copy of a board unit below the top rank, or a new unit while the board has room. On a full board only
    /// copies are useful: nothing is replaced.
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

        /// <summary>Claims the card (<see cref="UsefulFaces"/> found it useful): a copy trains its board unit, anything else joins the board.</summary>
        public void Claim(CatalogEntry card)
        {
            int index = entries.IndexOf(card);
            if (index >= 0)
            {
                copies[index]++;
                return;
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

            return entries.Count < boardSize;
        }
    }
}
