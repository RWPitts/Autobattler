using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>
    /// One unit's totals for a fight, in whole numbers. <see cref="DeathTick"/> is <see cref="NOT_DEAD"/> for a
    /// survivor. Damage counts every point the events report (so overkill is included); healing counts the HP
    /// actually restored.
    /// </summary>
    public readonly struct UnitRecap
    {
        public const int NOT_DEAD = -1;

        public UnitRecap(int id, Team team, string name, int starLevel, int damageDealt, int damageTaken, int healingDone, int deathTick)
        {
            Id = id;
            Team = team;
            Name = name;
            StarLevel = starLevel;
            DamageDealt = damageDealt;
            DamageTaken = damageTaken;
            HealingDone = healingDone;
            DeathTick = deathTick;
        }

        public int Id { get; }
        public Team Team { get; }

        /// <summary>The unit definition's name (the name text key when the unit comes from a UnitAsset).</summary>
        public string Name { get; }

        public int StarLevel { get; }
        public int DamageDealt { get; }
        public int DamageTaken { get; }
        public int HealingDone { get; }

        /// <summary>The tick the unit died on, or <see cref="NOT_DEAD"/>.</summary>
        public int DeathTick { get; }

        public bool Survived => DeathTick == NOT_DEAD;
    }

    /// <summary>
    /// The end-of-fight summary: every unit's damage dealt, damage taken, healing done and time of death, built from a
    /// <see cref="BattleResult"/>. Each team lists its units by damage dealt, most first, and by unit id on ties.
    /// </summary>
    public sealed class FightRecap
    {
        private FightRecap(IReadOnlyList<UnitRecap> teamA, IReadOnlyList<UnitRecap> teamB)
        {
            TeamA = teamA;
            TeamB = teamB;
        }

        public IReadOnlyList<UnitRecap> TeamA { get; }
        public IReadOnlyList<UnitRecap> TeamB { get; }

        public static FightRecap Build(BattleResult result)
        {
            int unitCount = result.Units.Count;
            var dealt = new int[unitCount];
            var taken = new int[unitCount];
            var healing = new int[unitCount];
            var deathTicks = new int[unitCount];
            for (int i = 0; i < unitCount; i++)
            {
                deathTicks[i] = UnitRecap.NOT_DEAD;
            }

            foreach (BattleEvent battleEvent in result.Events)
            {
                switch (battleEvent.Type)
                {
                    case BattleEventType.Damaged:
                        taken[battleEvent.UnitId] += battleEvent.Amount;
                        AddToSource(dealt, battleEvent);
                        break;
                    case BattleEventType.Healed:
                        AddToSource(healing, battleEvent);
                        break;
                    case BattleEventType.Died:
                        deathTicks[battleEvent.UnitId] = battleEvent.Tick;
                        break;
                }
            }

            var teamA = new List<UnitRecap>();
            var teamB = new List<UnitRecap>();
            foreach (UnitFinalState unit in result.Units)
            {
                var recap = new UnitRecap(unit.Id, unit.Team, unit.Definition.Name, unit.StarLevel, dealt[unit.Id], taken[unit.Id], healing[unit.Id], deathTicks[unit.Id]);
                (unit.Team == Team.TeamA ? teamA : teamB).Add(recap);
            }

            teamA.Sort(ByDamageDealt);
            teamB.Sort(ByDamageDealt);
            return new FightRecap(teamA, teamB);
        }

        private static void AddToSource(int[] totals, BattleEvent battleEvent)
        {
            if (battleEvent.OtherUnitId != BattleEvent.NO_UNIT)
            {
                totals[battleEvent.OtherUnitId] += battleEvent.Amount;
            }
        }

        private static int ByDamageDealt(UnitRecap first, UnitRecap second)
        {
            int byDamage = second.DamageDealt.CompareTo(first.DamageDealt);
            return byDamage != 0 ? byDamage : first.Id.CompareTo(second.Id);
        }
    }
}
