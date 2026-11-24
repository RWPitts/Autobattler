using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>Finds which of the player's board units fell in a fight, from the simulated result.</summary>
    public static class FightFallen
    {
        /// <summary>
        /// The board slots of the player's units that fell, in unit-id order. Units move during a fight, so each fallen
        /// unit is mapped back to the slot it started on by its unit id: team A's ids run through the board's units in the
        /// order the team was built (row by row), and the board has not changed since.
        /// </summary>
        public static List<Slot> SlotsOf(Roster roster, BattleResult result)
        {
            List<Slot> fightOrder = TeamBuilder.FightOrder(roster);
            var fallen = new List<Slot>();
            foreach (UnitFinalState unit in result.Units)
            {
                if (unit.Team == Team.TeamA && !unit.IsAlive && !unit.IsSummoned && unit.Id < fightOrder.Count)
                {
                    fallen.Add(fightOrder[unit.Id]);
                }
            }

            return fallen;
        }
    }
}
