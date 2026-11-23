using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// Fights teams of catalog units against each other with the simulation, the way the game does (class counters on),
    /// once per formation trial of the first team. The second team stays where it is put.
    /// </summary>
    public sealed class BalanceFights
    {
        private readonly Func<string, UnitDefinition> definitionOf;
        private readonly CounterTable counters;

        /// <param name="catalog">The units that boards are built from.</param>
        /// <param name="definitionOf">Turns a catalog id into the unit's stats (the game layer supplies it).</param>
        /// <param name="counters">The class counters the fights use; <see cref="ClassCounters.BuildTable"/> is the game's.</param>
        public BalanceFights(UnitCatalog catalog, Func<string, UnitDefinition> definitionOf, CounterTable counters)
        {
            Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.definitionOf = definitionOf ?? throw new ArgumentNullException(nameof(definitionOf));
            this.counters = counters ?? throw new ArgumentNullException(nameof(counters));
        }

        public UnitCatalog Catalog { get; }

        /// <summary>The stats of a catalog unit.</summary>
        public UnitDefinition DefinitionOf(CatalogEntry entry)
        {
            return definitionOf(entry.Id);
        }

        /// <summary>Units as an enemy team, in the centred formation.</summary>
        public TeamSetup EnemyTeam(IReadOnlyList<BoardUnit> units)
        {
            return BoardFormation.Place(units, 0, definitionOf, true);
        }

        /// <summary>An enemy group as it is on a floor: each unit at the rank it has there.</summary>
        public TeamSetup EnemyTeam(EnemyGroup group, int floor)
        {
            return group.BuildTeam(definitionOf, floor);
        }

        /// <summary>Fights every trial and counts the first team's results.</summary>
        public TrialTally Fight(IReadOnlyList<BoardUnit> board, TeamSetup enemy)
        {
            var tally = new TrialTally();
            for (int trial = 0; trial < BalanceRules.TRIALS; trial++)
            {
                tally = tally.Add(FightTrial(board, enemy, trial));
            }

            return tally;
        }

        /// <summary>True when the board wins a majority of the trials. Stops as soon as that is settled.</summary>
        public bool Beats(IReadOnlyList<BoardUnit> board, TeamSetup enemy)
        {
            var tally = new TrialTally();
            for (int trial = 0; trial < BalanceRules.TRIALS; trial++)
            {
                tally = tally.Add(FightTrial(board, enemy, trial));
                int remaining = BalanceRules.TRIALS - trial - 1;
                if (tally.IsWon || tally.Wins + remaining < BalanceRules.WIN_TRIALS)
                {
                    break;
                }
            }

            return tally.IsWon;
        }

        /// <summary>True when the board, stood in the formation, wins against the enemy, and wins again with the formation mirrored left to right.</summary>
        public bool BeatsInFormation(IReadOnlyList<BoardUnit> board, TeamSetup enemy, ReferenceFormation formation)
        {
            foreach (bool mirrored in new[] { false, true })
            {
                TeamSetup team = BoardFormation.Place(board, formation, mirrored, definitionOf);
                if (FightOutcomes.Of(BattleEngine.Simulate(1, team, enemy, counters)) != FightOutcome.Win)
                {
                    return false;
                }
            }

            return true;
        }

        private FightOutcome FightTrial(IReadOnlyList<BoardUnit> board, TeamSetup enemy, int trial)
        {
            TeamSetup team = BoardFormation.Place(board, trial, definitionOf, false);
            return FightOutcomes.Of(BattleEngine.Simulate(trial + 1, team, enemy, counters));
        }
    }
}
