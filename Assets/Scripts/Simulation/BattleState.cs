using System;
using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>Everything a fight holds: the clock, the units, the board, the events so far.</summary>
    internal sealed class BattleState
    {
        private const int EXTRA_UNIT_CAPACITY = 8;

        public BattleState(int seed, TeamSetup teamA, TeamSetup teamB)
        {
            Random = new SeededRandom(seed);
            Grid = new BattleGrid();
            Events = new List<BattleEvent>(512);

            Units = new List<BattleUnit>(teamA.Placements.Count + teamB.Placements.Count + EXTRA_UNIT_CAPACITY);
            int nextId = AddTeam(Team.TeamA, teamA, 0);
            AddTeam(Team.TeamB, teamB, nextId);
            teamATraits = TraitCounts.For(teamA);
            teamBTraits = TraitCounts.For(teamB);
            RangerAim.GiveRangeBonus(this);
        }

        private readonly TraitCounts teamATraits;
        private readonly TraitCounts teamBTraits;
        private readonly HashSet<ClassCapstone> capstones = new HashSet<ClassCapstone>();

        public int Tick { get; set; }
        /// <summary>Indexed by unit id: team A's placements, team B's, then every unit grown in the fight in the order it appeared.</summary>
        public List<BattleUnit> Units { get; }
        public BattleGrid Grid { get; }
        public List<BattleEvent> Events { get; }

        /// <summary>The Snares traps still waiting on the board (see <see cref="SnareTraps"/>).</summary>
        public List<SnareTrap> Traps { get; } = new List<SnareTrap>();

        /// <summary>The burning cells still alight (see <see cref="BurningCells"/>).</summary>
        public List<CellFire> Fires { get; } = new List<CellFire>();

        /// <summary>Seeded for the fight. No Phase 1 rule draws from it; random abilities will.</summary>
        public SeededRandom Random { get; }

        /// <summary>The team's traits, counted from its placements when the fight began.</summary>
        public TraitCounts TraitsOf(Team team)
        {
            return team == Team.TeamA ? teamATraits : teamBTraits;
        }

        /// <summary>Whether the unit has the origin and its team reaches the breakpoint.</summary>
        public bool HasOriginTrait(BattleUnit unit, UnitOrigin origin, int breakpoint)
        {
            return unit.Definition.Origin == origin && TraitsOf(unit.Team).HasOrigin(origin, breakpoint);
        }

        /// <summary>
        /// Whether the unit has the class's rule (see <see cref="ClassIds"/>): every unit of the class has it, on both teams, each for
        /// itself, and so does a unit ascended into the class. A unit grown in the fight never has one, even with a class of its own
        /// (a treant is a Druid). A Dominated unit keeps it.
        /// </summary>
        public bool HasClassRule(BattleUnit unit, int classId)
        {
            return unit.Summoner == null && (unit.Definition.ClassId == classId || unit.AscendedClass == classId);
        }

        /// <summary>Whether the unit has the class's upgrade: its own class, and a level of <see cref="TraitRules.CLASS_UPGRADE_LEVEL"/> or more. An ascended class never brings it.</summary>
        public bool HasClassUpgrade(BattleUnit unit, int classId)
        {
            return HasClassRule(unit, classId) && unit.Definition.ClassId == classId && unit.Rank >= TraitRules.CLASS_UPGRADE_LEVEL;
        }

        /// <summary>Whether any unit placed before the fight has the capstone, so a capstone no unit has costs nothing to check.</summary>
        public bool HasCapstone(ClassCapstone capstone)
        {
            return capstones.Contains(capstone);
        }

        public void Emit(BattleEvent battleEvent)
        {
            Events.Add(battleEvent);
        }

        /// <summary>
        /// Puts a new unit on the board mid-fight, with the next unit id, and tells the event list. The cell must be free. A thornbush
        /// (see <see cref="DruidThornbush"/>) is a blocker: it never acts.
        /// </summary>
        public BattleUnit AddSummoned(BattleUnit summoner, UnitDefinition definition, Cell cell, bool isThornbush = false)
        {
            var unit = new BattleUnit(Units.Count, summoner.HomeTeam, new UnitPlacement(definition, summoner.Rank, cell), summoner) { IsBlocker = isThornbush };
            Units.Add(unit);
            Grid.Place(unit);
            Emit(BattleEvent.Summoned(Tick, unit.Id, summoner.Id, cell, unit.MaxHp, isThornbush));
            return unit;
        }

        /// <summary>Whether the team has a living unit, counted by home team: a unit a Dominate holds on the other side still counts for its own.</summary>
        public bool HasLivingUnits(Team team)
        {
            foreach (BattleUnit unit in Units)
            {
                if (unit.IsAlive && unit.HomeTeam == team)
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
                capstones.Add(placement.Capstone);
                capstones.Add(placement.SecondCapstone);
                Units.Add(unit);
                Grid.Place(unit);
                id++;
            }

            return id;
        }
    }
}
