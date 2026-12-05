using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>Finds which of the player's board units fell in a fight, from the simulated result.</summary>
    public static class FightFallen
    {
        /// <summary>
        /// The board slots of the player's units that fell, in the order they fell (the order of the fight's
        /// <see cref="BattleEventType.Died"/> events), so the first is the first to fall. Units move during a fight, so each
        /// fallen unit is mapped back to the slot it started on by its unit id: team A's ids run through the board's units in
        /// the order the team was built (row by row), and the board has not changed since.
        /// </summary>
        public static List<Slot> SlotsOf(Roster roster, BattleResult result)
        {
            List<Slot> fightOrder = TeamBuilder.FightOrder(roster);
            var fallenIds = new HashSet<int>();
            foreach (UnitFinalState unit in result.Units)
            {
                if (unit.Team == Team.TeamA && !unit.IsAlive && !unit.IsSummoned && unit.Id < fightOrder.Count)
                {
                    fallenIds.Add(unit.Id);
                }
            }

            var fallen = new List<Slot>();
            foreach (BattleEvent battleEvent in result.Events)
            {
                if (battleEvent.Type == BattleEventType.Died && fallenIds.Remove(battleEvent.UnitId))
                {
                    fallen.Add(fightOrder[battleEvent.UnitId]);
                }
            }

            foreach (UnitFinalState unit in result.Units)
            {
                if (fallenIds.Contains(unit.Id))
                {
                    fallen.Add(fightOrder[unit.Id]);
                }
            }

            return fallen;
        }
    }
}
