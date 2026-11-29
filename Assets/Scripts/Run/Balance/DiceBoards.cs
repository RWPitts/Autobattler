using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The simulated <see cref="DiceBoard"/>s of every floor: <see cref="BalanceRules.RANDOM_BOARDS"/> per floor from fixed
    /// seeds, built once. The imperfect board check fights with them, and their mean tier points are the tier points a
    /// player is expected to have on the floor.
    /// </summary>
    public sealed class DiceBoards
    {
        private const uint FLOOR_MIX = 0x9E3779B1u;
        private const uint BOARD_MIX = 0x85EBCA6Bu;

        private readonly UnitCatalog catalog;
        private readonly Dictionary<int, BoardUnit[][]> boardsByFloor = new Dictionary<int, BoardUnit[][]>();

        public DiceBoards(UnitCatalog catalog)
        {
            this.catalog = catalog;
        }

        /// <summary>The boards of a floor; the same on every call.</summary>
        public IReadOnlyList<BoardUnit[]> BoardsOn(int floor)
        {
            if (!boardsByFloor.TryGetValue(floor, out BoardUnit[][] boards))
            {
                boards = new BoardUnit[BalanceRules.RANDOM_BOARDS][];
                for (int index = 0; index < boards.Length; index++)
                {
                    boards[index] = DiceBoard.Build(catalog, floor, new SeededRandom(BoardSeed(floor, index)));
                }

                boardsByFloor[floor] = boards;
            }

            return boards;
        }

        /// <summary>The mean tier points of the floor's boards, rounded to the nearest point.</summary>
        public int TierPointsAtFloor(int floor)
        {
            IReadOnlyList<BoardUnit[]> boards = BoardsOn(floor);
            int total = 0;
            foreach (BoardUnit[] board in boards)
            {
                foreach (BoardUnit unit in board)
                {
                    total += unit.TierPoints;
                }
            }

            return (total + boards.Count / 2) / boards.Count;
        }

        private static int BoardSeed(int floor, int index)
        {
            unchecked
            {
                uint mixed = (uint)BalanceRules.RANDOM_BOARD_SEED ^ ((uint)floor * FLOOR_MIX) ^ ((uint)index * BOARD_MIX);
                return (int)new SeededRandom((int)mixed).NextUInt();
            }
        }
    }
}
