using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// A board an imperfect player might field on a floor: a random class rotation, shop cards rolled at the party level's
    /// odds, every new unit that fits the expected unit gold bought until the board is full, and the gold left spent on
    /// training copies of random units. Every unit has the fight XP of the floors before.
    /// </summary>
    public static class RandomBoard
    {
        public static BoardUnit[] Build(UnitCatalog catalog, int floor, SeededRandom random)
        {
            var shop = new ShopRoller(catalog, ClassRotation.Pick(random));
            int gold = BalanceEconomy.UnitGoldAtFloor(floor);
            var entries = new List<CatalogEntry>();
            gold -= Fill(shop, entries, BalanceEconomy.BoardSizeAtFloor(floor), BalanceEconomy.PartyLevelAtFloor(floor), gold, random);
            int fightXp = BalanceEconomy.FightXpBeforeFloor(floor);
            var copies = new int[entries.Count];
            Train(entries, copies, fightXp, gold, random);
            var board = new BoardUnit[entries.Count];
            for (int i = 0; i < board.Length; i++)
            {
                board[i] = BoardUnit.Trained(entries[i], copies[i], fightXp);
            }

            return board;
        }

        /// <summary>Buys new units from rolled cards until the board is full, the rolls run out or a roll finds no unit. Returns the gold spent.</summary>
        private static int Fill(ShopRoller shop, List<CatalogEntry> entries, int boardSize, int partyLevel, int gold, SeededRandom random)
        {
            int spent = 0;
            for (int roll = 0; roll < BalanceRules.RANDOM_BOARD_MAX_ROLLS && entries.Count < boardSize; roll++)
            {
                CatalogEntry card = shop.Roll(partyLevel, random);
                if (card == null)
                {
                    break;
                }

                if (!entries.Contains(card) && card.Price <= gold - spent)
                {
                    entries.Add(card);
                    spent += card.Price;
                }
            }

            return spent;
        }

        /// <summary>Buys training copies one at a time for random units that are below the top rank and whose price fits the gold left.</summary>
        private static void Train(List<CatalogEntry> entries, int[] copies, int fightXp, int gold, SeededRandom random)
        {
            var trainable = new List<int>();
            while (true)
            {
                trainable.Clear();
                for (int i = 0; i < entries.Count; i++)
                {
                    if (entries[i].Price <= gold && BoardUnit.Trained(entries[i], copies[i], fightXp).Rank < SimulationRules.MAX_RANK)
                    {
                        trainable.Add(i);
                    }
                }

                if (trainable.Count == 0)
                {
                    return;
                }

                int picked = trainable[random.NextInt(trainable.Count)];
                copies[picked]++;
                gold -= entries[picked].Price;
            }
        }
    }
}
