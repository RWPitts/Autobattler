using System;
using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>Everything a fight holds: the clock, the units, the board, the events so far.</summary>
    internal sealed class BattleState
    {
        public BattleState(int seed, TeamSetup teamA, TeamSetup teamB, CounterTable counters)
        {
            Random = new SeededRandom(seed);
            Counters = counters;
            Grid = new BattleGrid();
            Events = new List<BattleEvent>(512);

            Units = new BattleUnit[teamA.Placements.Count + teamB.Placements.Count];
            int nextId = AddTeam(Team.TeamA, teamA, 0);
            AddTeam(Team.TeamB, teamB, nextId);
        }

        public int Tick { get; set; }
        public BattleUnit[] Units { get; }
        public BattleGrid Grid { get; }
        public List<BattleEvent> Events { get; }
        public CounterTable Counters { get; }

        /// <summary>Seeded for the fight. No Phase 1 rule draws from it; random abilities will.</summary>
        public SeededRandom Random { get; }

        public void Emit(BattleEvent battleEvent)
        {
            Events.Add(battleEvent);
        }

        public bool HasLivingUnits(Team team)
        {
            foreach (BattleUnit unit in Units)
            {
                if (unit.IsAlive && unit.Team == team)
                {
                    return true;
                }
            }

            return false;
        }

        private int AddTeam(Team team, TeamSetup setup, int firstId)
        {
            int id = firstId;
            foreach (UnitPlacement placement in setup.Placements)
            {
                if (!BattleGrid.IsInTeamHalf(team, placement.Cell))
                {
                    throw new ArgumentException(team + " has a unit outside its half of the board: " + placement.Cell);
                }

                if (!Grid.IsFree(placement.Cell))
                {
                    throw new ArgumentException("Two units share the cell " + placement.Cell);
                }

                var unit = new BattleUnit(id, team, placement);
                Units[id] = unit;
                Grid.Place(unit);
                id++;
            }

            return id;
        }
    }
}
