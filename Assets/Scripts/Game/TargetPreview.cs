using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler
{
    /// <summary>One line of the first-target preview: the unit on <see cref="From"/> would attack the unit on <see cref="To"/> first.</summary>
    public readonly struct TargetLine
    {
        public TargetLine(Team team, Cell from, Cell to)
        {
            Team = team;
            From = from;
            To = to;
        }

        /// <summary>The team of the unit the line starts at.</summary>
        public Team Team { get; }

        public Cell From { get; }
        public Cell To { get; }
    }

    /// <summary>
    /// Works out the first-target lines of a prep screen board: for every unit, a line to the unit the simulation
    /// would have it attack first. The choice itself is made by <see cref="FirstTargets"/>, which uses the fight's own
    /// targeting, so the preview and the fight agree. Plain code, no Unity types.
    /// </summary>
    public static class TargetPreview
    {
        /// <summary>One line for each unit that has a target, the player's units first, then the enemy's.</summary>
        public static List<TargetLine> LinesOf(TeamSetup player, TeamSetup enemy)
        {
            int[] targets = FirstTargets.Of(player, enemy);
            int playerCount = player.Placements.Count;
            var lines = new List<TargetLine>();
            for (int id = 0; id < targets.Length; id++)
            {
                if (targets[id] == FirstTargets.NONE)
                {
                    continue;
                }

                Team team = id < playerCount ? Team.TeamA : Team.TeamB;
                lines.Add(new TargetLine(team, CellOf(id, player, enemy), CellOf(targets[id], player, enemy)));
            }

            return lines;
        }

        private static Cell CellOf(int unitId, TeamSetup player, TeamSetup enemy)
        {
            int playerCount = player.Placements.Count;
            return unitId < playerCount ? player.Placements[unitId].Cell : enemy.Placements[unitId - playerCount].Cell;
        }
    }
}
