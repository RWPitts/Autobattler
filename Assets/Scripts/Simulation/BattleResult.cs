using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>A unit's state when the fight ended. A dead unit keeps the cell it died on and 0 HP. Units placed before the fight come first, then the ones grown during it.</summary>
    public readonly struct UnitFinalState
    {
        public UnitFinalState(int id, Team team, UnitDefinition definition, int rank, Cell cell, int hp, int maxHp, int mana, bool isAlive, int summonerId = BattleEvent.NO_UNIT)
        {
            Id = id;
            Team = team;
            Definition = definition;
            Rank = rank;
            Cell = cell;
            Hp = hp;
            MaxHp = maxHp;
            Mana = mana;
            IsAlive = isAlive;
            SummonerId = summonerId;
        }

        public int Id { get; }
        public Team Team { get; }
        public UnitDefinition Definition { get; }
        public int Rank { get; }
        public Cell Cell { get; }
        public int Hp { get; }
        public int MaxHp { get; }
        public int Mana { get; }
        public bool IsAlive { get; }

        /// <summary>The id of the unit that grew this one, or <see cref="BattleEvent.NO_UNIT"/> for a unit placed before the fight.</summary>
        public int SummonerId { get; }

        /// <summary>True for a unit grown during the fight (a treant): it is not one of the team's placed units.</summary>
        public bool IsSummoned => SummonerId != BattleEvent.NO_UNIT;
    }

    /// <summary>The whole fight: who won, when it ended, every event in order, and each unit's final state.</summary>
    public sealed class BattleResult
    {
        internal BattleResult(BattleWinner winner, int endTick, IReadOnlyList<BattleEvent> events, IReadOnlyList<UnitFinalState> units)
        {
            Winner = winner;
            EndTick = endTick;
            Events = events;
            Units = units;
        }

        public BattleWinner Winner { get; }

        /// <summary>The tick of the FightEnded event: the tick the last unit of a side fell, or MAX_TICKS for a timeout (a safety cap that sudden death keeps fights from reaching).</summary>
        public int EndTick { get; }

        public IReadOnlyList<BattleEvent> Events { get; }

        /// <summary>Indexed by unit id: team A's placed units, team B's, then the units grown during the fight (see <see cref="UnitFinalState.IsSummoned"/>).</summary>
        public IReadOnlyList<UnitFinalState> Units { get; }
    }
}
