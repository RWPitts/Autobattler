using System;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// One enemy unit of a group: its catalog id, the floor of the group's stage it joins on, its rank when it joins,
    /// how its rank rises after that (a step of ranks every few floors) and its cell (columns 0-6, rows 3-5, the enemy half).
    /// </summary>
    public readonly struct EnemyPlacement
    {
        /// <param name="rank">The rank on the floor the unit joins.</param>
        /// <param name="riseEvery">The rank rises every this many floors after the unit joins; 0 means it never rises.</param>
        /// <param name="riseStep">How many ranks it gains each time it rises (1 or more).</param>
        /// <param name="joinOffset">The unit joins this many floors after the first floor of the group's stage; 0 means it is there from the start.</param>
        public EnemyPlacement(string unitId, int rank, int riseEvery, int riseStep, Cell cell, int joinOffset = 0)
        {
            if (string.IsNullOrEmpty(unitId))
            {
                throw new ArgumentException("An enemy needs a unit id.", nameof(unitId));
            }

            if (rank < 1 || rank > SimulationRules.MAX_RANK)
            {
                throw new ArgumentOutOfRangeException(nameof(rank));
            }

            if (riseEvery < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(riseEvery));
            }

            if (riseStep < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(riseStep));
            }

            if (joinOffset < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(joinOffset));
            }

            bool inEnemyHalf = cell.Column >= 0 && cell.Column < SimulationRules.COLUMNS
                && cell.Row >= SimulationRules.ROWS_PER_TEAM && cell.Row < SimulationRules.ROWS;
            if (!inEnemyHalf)
            {
                throw new ArgumentOutOfRangeException(nameof(cell), "Enemies stand in rows 3 to 5.");
            }

            UnitId = unitId;
            Rank = rank;
            RiseEvery = riseEvery;
            RiseStep = riseStep;
            Cell = cell;
            JoinOffset = joinOffset;
        }

        public string UnitId { get; }

        /// <summary>The rank on the floor the unit joins.</summary>
        public int Rank { get; }

        /// <summary>Floors between rises after the unit joins; 0 means the rank stays.</summary>
        public int RiseEvery { get; }

        /// <summary>Ranks gained at each rise.</summary>
        public int RiseStep { get; }

        public Cell Cell { get; }

        /// <summary>Floors after the stage's first floor that the unit joins on; 0 means it is there from the start.</summary>
        public int JoinOffset { get; }

        /// <summary>True when the unit has joined by this floor of a stage that starts on <paramref name="firstFloor"/>.</summary>
        public bool IsPresentOn(int floor, int firstFloor)
        {
            return IsPresentOn(JoinOffset, floor, firstFloor);
        }

        /// <summary>The rank on a floor: the rank it joined with plus the step for every <see cref="RiseEvery"/> floors since it joined, at most the maximum rank.</summary>
        public int RankAt(int floor, int firstFloor)
        {
            return RankOnFloor(Rank, RiseEvery, RiseStep, floor, firstFloor + JoinOffset);
        }

        /// <summary>The joining rule itself, for any source of a join offset (an asset entry, a placement).</summary>
        public static bool IsPresentOn(int joinOffset, int floor, int firstFloor)
        {
            return floor >= firstFloor + joinOffset;
        }

        /// <summary>The rank rule itself, for any source of a starting rank and a rise (an asset entry, a placement).</summary>
        public static int RankOnFloor(int startRank, int riseEvery, int riseStep, int floor, int firstFloor)
        {
            if (riseEvery <= 0)
            {
                return startRank;
            }

            return Math.Min(SimulationRules.MAX_RANK, startRank + riseStep * (Math.Max(0, floor - firstFloor) / riseEvery));
        }
    }
}
