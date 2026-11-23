using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>Every catalog unit fighting every other one alone, at the same star level.</summary>
    public sealed class DuelMatrix
    {
        private readonly TrialTally[,] tallies;

        public DuelMatrix(BalanceFights fights, int starLevel)
        {
            Entries = fights.Catalog.Entries;
            StarLevel = starLevel;
            tallies = new TrialTally[Entries.Count, Entries.Count];
            for (int a = 0; a < Entries.Count; a++)
            {
                for (int b = 0; b < Entries.Count; b++)
                {
                    if (a != b)
                    {
                        var first = new[] { new BoardUnit(Entries[a], starLevel) };
                        var second = new[] { new BoardUnit(Entries[b], starLevel) };
                        tallies[a, b] = fights.Fight(first, fights.EnemyTeam(second));
                    }
                }
            }
        }

        public IReadOnlyList<CatalogEntry> Entries { get; }
        public int StarLevel { get; }

        /// <summary>The trials unit a won, drew and lost against unit b (both indices into <see cref="Entries"/>).</summary>
        public TrialTally Result(int a, int b)
        {
            return tallies[a, b];
        }

        /// <summary>How many of the other units this unit beats (a majority of the trials).</summary>
        public int DuelsWon(int unit)
        {
            int won = 0;
            for (int other = 0; other < Entries.Count; other++)
            {
                if (other != unit && tallies[unit, other].IsWon)
                {
                    won++;
                }
            }

            return won;
        }

        /// <summary>The number of opponents each unit has (every other unit).</summary>
        public int OpponentCount => Entries.Count - 1;
    }
}
