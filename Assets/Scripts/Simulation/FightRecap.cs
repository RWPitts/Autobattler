using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>
    /// One unit's totals for a fight, in whole numbers. <see cref="DeathTick"/> is <see cref="NOT_DEAD"/> for a
    /// survivor. Damage counts every point the events report (so overkill is included, and so is the part a shield
    /// took); healing counts the HP actually restored, a Death Ward's heal, and the damage a unit's shields took off
    /// its allies (credited to whoever gave the shield last).
    /// </summary>
    public readonly struct UnitRecap
    {
        public const int NOT_DEAD = -1;

        public UnitRecap(int id, Team team, string name, int rank, int damageDealt, int damageTaken, int healingDone, int deathTick)
        {
            Id = id;
            Team = team;
            Name = name;
            Rank = rank;
            DamageDealt = damageDealt;
            DamageTaken = damageTaken;
            HealingDone = healingDone;
            DeathTick = deathTick;
        }

        public int Id { get; }
        public Team Team { get; }

        /// <summary>The unit definition's name (the name text key when the unit comes from a UnitAsset).</summary>
        public string Name { get; }

        public int Rank { get; }
        public int DamageDealt { get; }
        public int DamageTaken { get; }
        public int HealingDone { get; }

        /// <summary>The tick the unit died on, or <see cref="NOT_DEAD"/>.</summary>
        public int DeathTick { get; }

        public bool Survived => DeathTick == NOT_DEAD;
    }

    /// <summary>
    /// The end-of-fight summary: every unit's damage dealt, damage taken, healing done and time of death, built from a
    /// <see cref="BattleResult"/>. Each team lists its units by damage dealt, most first, and by unit id on ties. A unit grown during the fight
    /// (a treant) is not listed: what it dealt and took counts for the unit that grew it.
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
            var shieldGivers = new int[unitCount];
            for (int i = 0; i < unitCount; i++)
            {
                deathTicks[i] = UnitRecap.NOT_DEAD;
                shieldGivers[i] = BattleEvent.NO_UNIT;
            }

            foreach (BattleEvent battleEvent in result.Events)
            {
                switch (battleEvent.Type)
                {
                    case BattleEventType.Damaged:
                        taken[battleEvent.UnitId] += battleEvent.Amount;
                        AddToSource(dealt, battleEvent);
                        if (battleEvent.Absorbed > 0 && shieldGivers[battleEvent.UnitId] != BattleEvent.NO_UNIT)
                        {
                            healing[shieldGivers[battleEvent.UnitId]] += battleEvent.Absorbed;
                        }

                        break;
                    case BattleEventType.Healed:
                    case BattleEventType.Saved:
                        AddToSource(healing, battleEvent);
                        break;
                    case BattleEventType.ShieldApplied:
                        shieldGivers[battleEvent.UnitId] = battleEvent.OtherUnitId;
                        break;
                    case BattleEventType.Died:
                        deathTicks[battleEvent.UnitId] = battleEvent.Tick;
                        break;
                    case BattleEventType.Regrew:
                        deathTicks[battleEvent.UnitId] = UnitRecap.NOT_DEAD;
                        break;
                }
            }

            CreditSummonersWithTheirUnits(result, dealt, taken, healing);

            var teamA = new List<UnitRecap>();
            var teamB = new List<UnitRecap>();
            foreach (UnitFinalState unit in result.Units)
            {
                if (unit.IsSummoned)
                {
                    continue;
                }

                var recap = new UnitRecap(unit.Id, unit.Team, unit.Definition.Name, unit.Rank, dealt[unit.Id], taken[unit.Id], healing[unit.Id], deathTicks[unit.Id]);
                (unit.Team == Team.TeamA ? teamA : teamB).Add(recap);
            }

            teamA.Sort(ByDamageDealt);
            teamB.Sort(ByDamageDealt);
            return new FightRecap(teamA, teamB);
        }

        /// <summary>The damage a summoned unit dealt and took, and the healing it gave, count for the unit that grew it; the summoned unit has no row of its own.</summary>
        private static void CreditSummonersWithTheirUnits(BattleResult result, int[] dealt, int[] taken, int[] healing)
        {
            foreach (UnitFinalState unit in result.Units)
            {
                if (unit.IsSummoned)
                {
                    dealt[unit.SummonerId] += dealt[unit.Id];
                    taken[unit.SummonerId] += taken[unit.Id];
                    healing[unit.SummonerId] += healing[unit.Id];
                }
            }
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
