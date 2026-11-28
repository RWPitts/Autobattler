using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// A board an imperfect player might field on a floor of a Dice run: a random class rotation and three uncarved
    /// dice, thrown on every prep so far at that prep's party level. Each throw claims a random useful face (a copy of a
    /// board unit below the top rank, or a new unit while the board has room); a throw with none is rethrown once while
    /// the rethrow gold lasts, else passed. Every unit has the fight XP of the floors before.
    /// </summary>
    public static class DiceBoard
    {
        public static BoardUnit[] Build(UnitCatalog catalog, int floor, SeededRandom random)
        {
            UnitClass[] rotation = ClassRotation.Pick(random);
            var roller = new DiceRoller(catalog, rotation);
            var dice = new RecruitDie[RunRules.DICE_COUNT];
            for (int die = 0; die < dice.Length; die++)
            {
                dice[die] = new RecruitDie(rotation);
            }

            int fightXp = BalanceEconomy.FightXpBeforeFloor(floor);
            var claims = new Claims(fightXp);
            int rethrows = 0;
            for (int prep = 1; prep <= floor; prep++)
            {
                int partyLevel = DiceEconomy.PartyLevelAtFloor(prep);
                int boardSize = RunRules.BoardSize(partyLevel);
                for (int roll = 0; roll < DiceEconomy.RollsAtPrep(prep); roll++)
                {
                    List<CatalogEntry> useful = claims.UsefulFaces(Throw(roller, dice, partyLevel, random), boardSize);
                    if (useful.Count == 0 && rethrows < DiceEconomy.RethrowsBeforeFloor(prep))
                    {
                        rethrows++;
                        useful = claims.UsefulFaces(Throw(roller, dice, partyLevel, random), boardSize);
                    }

                    if (useful.Count > 0)
                    {
                        claims.Claim(useful[random.NextInt(useful.Count)]);
                    }
                }
            }

            return claims.Board();
        }

        private static CatalogEntry[] Throw(DiceRoller roller, RecruitDie[] dice, int partyLevel, SeededRandom random)
        {
            var cards = new CatalogEntry[dice.Length];
            for (int die = 0; die < dice.Length; die++)
            {
                cards[die] = roller.Throw(dice[die], partyLevel, random).Unit;
            }

            return cards;
        }

        /// <summary>The units claimed so far and how many training copies each has.</summary>
        private sealed class Claims
        {
            private readonly int fightXp;
            private readonly List<CatalogEntry> entries = new List<CatalogEntry>();
            private readonly List<int> copies = new List<int>();
            private readonly List<CatalogEntry> useful = new List<CatalogEntry>();

            public Claims(int fightXp)
            {
                this.fightXp = fightXp;
            }

            /// <summary>The thrown units worth claiming; the list is reused by the next call.</summary>
            public List<CatalogEntry> UsefulFaces(CatalogEntry[] cards, int boardSize)
            {
                useful.Clear();
                foreach (CatalogEntry card in cards)
                {
                    if (card == null)
                    {
                        continue;
                    }

                    int index = entries.IndexOf(card);
                    bool isUseful = index < 0
                        ? entries.Count < boardSize
                        : BoardUnit.Trained(card, copies[index], fightXp).Rank < SimulationRules.MAX_RANK;
                    if (isUseful)
                    {
                        useful.Add(card);
                    }
                }

                return useful;
            }

            public void Claim(CatalogEntry card)
            {
                int index = entries.IndexOf(card);
                if (index < 0)
                {
                    entries.Add(card);
                    copies.Add(0);
                }
                else
                {
                    copies[index]++;
                }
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
        }
    }
}
