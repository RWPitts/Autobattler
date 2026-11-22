using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>A unit's state when the fight ended. A dead unit keeps the cell it died on and 0 HP.</summary>
    public readonly struct UnitFinalState
    {
        public UnitFinalState(int id, Team team, UnitDefinition definition, int starLevel, Cell cell, int hp, int maxHp, int mana, bool isAlive)
        {
            Id = id;
            Team = team;
            Definition = definition;
            StarLevel = starLevel;
            Cell = cell;
            Hp = hp;
            MaxHp = maxHp;
            Mana = mana;
            IsAlive = isAlive;
        }

        public int Id { get; }
        public Team Team { get; }
        public UnitDefinition Definition { get; }
        public int StarLevel { get; }
        public Cell Cell { get; }
        public int Hp { get; }
        public int MaxHp { get; }
        public int Mana { get; }
        public bool IsAlive { get; }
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

        /// <summary>The tick of the FightEnded event: the tick the last unit of a side fell, or MAX_TICKS for a timeout.</summary>
        public int EndTick { get; }

        public IReadOnlyList<BattleEvent> Events { get; }

        /// <summary>Indexed by unit id.</summary>
        public IReadOnlyList<UnitFinalState> Units { get; }
    }
}
