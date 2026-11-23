using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>Matchups that show whether a unit's price matches its power: the same gold or the same team size on each side.</summary>
    public sealed class CostMatchups
    {
        private const int CHEAP = 1;
        private const int MIDDLE = 2;
        private const int DEAR = 3;

        private readonly BalanceFights fights;

        public CostMatchups(BalanceFights fights)
        {
            this.fights = fights;
        }

        /// <summary>Each 3 gold unit at 1 star against each 1 gold unit at 2 stars: both cost 3 gold.</summary>
        public List<CostMatchup> DearOneStarVsCheapTwoStar()
        {
            var matchups = new List<CostMatchup>();
            foreach (CatalogEntry dear in EntriesOfPrice(DEAR))
            {
                foreach (CatalogEntry cheap in EntriesOfPrice(CHEAP))
                {
                    var first = new[] { new BoardUnit(dear, 1) };
                    var second = new[] { new BoardUnit(cheap, 2) };
                    matchups.Add(new CostMatchup(dear.Class + " 1* vs " + cheap.Class + " 2*", Fight(first, second)));
                }
            }

            return matchups;
        }

        /// <summary>A 3 gold unit against three copies of a 1 gold unit, and a 2 gold unit against two copies: the same gold, all at 1 star.</summary>
        public List<CostMatchup> OneUnitVsCheapCopies()
        {
            var matchups = new List<CostMatchup>();
            foreach (int price in new[] { MIDDLE, DEAR })
            {
                foreach (CatalogEntry single in EntriesOfPrice(price))
                {
                    foreach (CatalogEntry cheap in EntriesOfPrice(CHEAP))
                    {
                        var first = new[] { new BoardUnit(single, 1) };
                        var second = new BoardUnit[price];
                        for (int i = 0; i < price; i++)
                        {
                            second[i] = new BoardUnit(cheap, 1);
                        }

                        matchups.Add(new CostMatchup(single.Class + " 1* vs " + price + " " + cheap.Class + " 1*", Fight(first, second)));
                    }
                }
            }

            return matchups;
        }

        /// <summary>
        /// A team of units of one price against a team of units of another, the same size and star level on both sides.
        /// A team repeats the units of its price in catalog order until it is full. Null when a price has no unit.
        /// </summary>
        public TrialTally? TierTeams(int price, int againstPrice, int teamSize, int starLevel)
        {
            BoardUnit[] first = TierTeam(price, teamSize, starLevel);
            BoardUnit[] second = TierTeam(againstPrice, teamSize, starLevel);
            return first == null || second == null ? (TrialTally?)null : Fight(first, second);
        }

        private TrialTally Fight(IReadOnlyList<BoardUnit> first, IReadOnlyList<BoardUnit> second)
        {
            return fights.Fight(first, fights.EnemyTeam(second));
        }

        private BoardUnit[] TierTeam(int price, int teamSize, int starLevel)
        {
            List<CatalogEntry> entries = EntriesOfPrice(price);
            if (entries.Count == 0)
            {
                return null;
            }

            var team = new BoardUnit[teamSize];
            for (int i = 0; i < teamSize; i++)
            {
                team[i] = new BoardUnit(entries[i % entries.Count], starLevel);
            }

            return team;
        }

        private List<CatalogEntry> EntriesOfPrice(int price)
        {
            var entries = new List<CatalogEntry>();
            foreach (CatalogEntry entry in fights.Catalog.Entries)
            {
                if (entry.Price == price)
                {
                    entries.Add(entry);
                }
            }

            return entries;
        }
    }
}
