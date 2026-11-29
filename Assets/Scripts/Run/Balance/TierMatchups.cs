using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>Matchups that show whether a unit's tier matches its power: the same tier points or the same team size on each side.</summary>
    public sealed class TierMatchups
    {
        private const int CHEAP = 1;
        private const int MIDDLE = 2;
        private const int DEAR = 3;

        private readonly BalanceFights fights;

        public TierMatchups(BalanceFights fights)
        {
            this.fights = fights;
        }

        /// <summary>Each tier 3 unit at rank 1 against each tier 1 unit trained with two copies (8 XP, so rank 2): both are worth 3 tier points.</summary>
        public List<TierMatchup> DearRankOneVsCheapTrained()
        {
            var matchups = new List<TierMatchup>();
            foreach (CatalogEntry dear in EntriesOfTier(DEAR))
            {
                foreach (CatalogEntry cheap in EntriesOfTier(CHEAP))
                {
                    var first = new[] { new BoardUnit(dear, 1) };
                    var second = new[] { BoardUnit.Trained(cheap, DEAR - CHEAP, 0) };
                    matchups.Add(new TierMatchup(dear.Class + " r1 vs " + cheap.Class + " r" + second[0].Rank + " trained", Fight(first, second)));
                }
            }

            return matchups;
        }

        /// <summary>A tier 3 unit against three copies of a tier 1 unit, and a tier 2 unit against two copies: the same tier points, all at rank 1.</summary>
        public List<TierMatchup> OneUnitVsCheapCopies()
        {
            var matchups = new List<TierMatchup>();
            foreach (int tier in new[] { MIDDLE, DEAR })
            {
                foreach (CatalogEntry single in EntriesOfTier(tier))
                {
                    foreach (CatalogEntry cheap in EntriesOfTier(CHEAP))
                    {
                        var first = new[] { new BoardUnit(single, 1) };
                        var second = new BoardUnit[tier];
                        for (int i = 0; i < tier; i++)
                        {
                            second[i] = new BoardUnit(cheap, 1);
                        }

                        matchups.Add(new TierMatchup(single.Class + " r1 vs " + tier + " " + cheap.Class + " r1", Fight(first, second)));
                    }
                }
            }

            return matchups;
        }

        /// <summary>
        /// A team of units of one tier against a team of units of another, the same size and rank on both sides.
        /// A team repeats the units of its tier in catalog order until it is full. Null when a tier has no unit.
        /// </summary>
        public TrialTally? TierTeams(int tier, int againstTier, int teamSize, int rank)
        {
            BoardUnit[] first = TierTeam(tier, teamSize, rank);
            BoardUnit[] second = TierTeam(againstTier, teamSize, rank);
            return first == null || second == null ? (TrialTally?)null : Fight(first, second);
        }

        private TrialTally Fight(IReadOnlyList<BoardUnit> first, IReadOnlyList<BoardUnit> second)
        {
            return fights.Fight(first, fights.EnemyTeam(second));
        }

        private BoardUnit[] TierTeam(int tier, int teamSize, int rank)
        {
            List<CatalogEntry> entries = EntriesOfTier(tier);
            if (entries.Count == 0)
            {
                return null;
            }

            var team = new BoardUnit[teamSize];
            for (int i = 0; i < teamSize; i++)
            {
                team[i] = new BoardUnit(entries[i % entries.Count], rank);
            }

            return team;
        }

        private List<CatalogEntry> EntriesOfTier(int tier)
        {
            var entries = new List<CatalogEntry>();
            foreach (CatalogEntry entry in fights.Catalog.Entries)
            {
                if (entry.Tier == tier)
                {
                    entries.Add(entry);
                }
            }

            return entries;
        }
    }
}
