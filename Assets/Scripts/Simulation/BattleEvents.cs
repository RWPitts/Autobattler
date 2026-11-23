namespace Autobattler.Simulation
{
    public enum BattleEventType
    {
        Moved,
        Attacked,
        Damaged,
        Cast,
        Healed,
        StatusApplied,
        StatusEnded,
        Died,
        FightEnded
    }

    /// <summary>
    /// One thing that happened in a fight. Which fields are filled depends on the type:
    /// <list type="bullet">
    /// <item>Moved: UnitId, From, To (also used for a leap's landing).</item>
    /// <item>Attacked: UnitId attacks OtherUnitId.</item>
    /// <item>Damaged: UnitId takes Amount from OtherUnitId (IsCrit, IsBackstab, DamageType).</item>
    /// <item>Cast: UnitId casts its ability on OtherUnitId.</item>
    /// <item>Healed: UnitId is healed for Amount by OtherUnitId (the HP actually restored).</item>
    /// <item>StatusApplied: UnitId gets Status for Amount ticks from OtherUnitId.</item>
    /// <item>StatusEnded: Status wears off UnitId.</item>
    /// <item>Died: UnitId dies.</item>
    /// <item>FightEnded: Winner.</item>
    /// </list>
    /// Unused unit ids are NO_UNIT. Events of one tick are in the order things resolve: casts and attacks, moves,
    /// damage, healing, statuses, deaths, expiries, the end of the fight.
    /// </summary>
    public readonly struct BattleEvent
    {
        public const int NO_UNIT = -1;

        private BattleEvent(
            int tick,
            BattleEventType type,
            int unitId = NO_UNIT,
            int otherUnitId = NO_UNIT,
            int amount = 0,
            bool isCrit = false,
            DamageType damageType = DamageType.Physical,
            StatusKind status = StatusKind.Stun,
            bool isBackstab = false,
            Cell fromCell = default,
            Cell toCell = default,
            BattleWinner winner = BattleWinner.Draw)
        {
            Tick = tick;
            Type = type;
            UnitId = unitId;
            OtherUnitId = otherUnitId;
            Amount = amount;
            IsCrit = isCrit;
            DamageType = damageType;
            Status = status;
            IsBackstab = isBackstab;
            From = fromCell;
            To = toCell;
            Winner = winner;
        }

        public int Tick { get; }
        public BattleEventType Type { get; }
        public int UnitId { get; }
        public int OtherUnitId { get; }
        public int Amount { get; }
        public bool IsCrit { get; }

        /// <summary>A backstabber's basic attack on a target that was attacking someone else: it dealt double damage.</summary>
        public bool IsBackstab { get; }
        public DamageType DamageType { get; }
        public StatusKind Status { get; }
        public Cell From { get; }
        public Cell To { get; }
        public BattleWinner Winner { get; }

        internal static BattleEvent Moved(int tick, int unitId, Cell fromCell, Cell toCell)
        {
            return new BattleEvent(tick, BattleEventType.Moved, unitId, fromCell: fromCell, toCell: toCell);
        }

        internal static BattleEvent Attacked(int tick, int unitId, int targetId)
        {
            return new BattleEvent(tick, BattleEventType.Attacked, unitId, targetId);
        }

        internal static BattleEvent Damaged(int tick, int unitId, int sourceId, int amount, bool isCrit, DamageType damageType, bool isBackstab = false)
        {
            return new BattleEvent(tick, BattleEventType.Damaged, unitId, sourceId, amount, isCrit, damageType, isBackstab: isBackstab);
        }

        internal static BattleEvent Cast(int tick, int unitId, int targetId)
        {
            return new BattleEvent(tick, BattleEventType.Cast, unitId, targetId);
        }

        internal static BattleEvent Healed(int tick, int unitId, int sourceId, int amount)
        {
            return new BattleEvent(tick, BattleEventType.Healed, unitId, sourceId, amount);
        }

        internal static BattleEvent StatusApplied(int tick, int unitId, int sourceId, StatusKind status, int ticks)
        {
            return new BattleEvent(tick, BattleEventType.StatusApplied, unitId, sourceId, ticks, status: status);
        }

        internal static BattleEvent StatusEnded(int tick, int unitId, StatusKind status)
        {
            return new BattleEvent(tick, BattleEventType.StatusEnded, unitId, status: status);
        }

        internal static BattleEvent Died(int tick, int unitId)
        {
            return new BattleEvent(tick, BattleEventType.Died, unitId);
        }

        internal static BattleEvent FightEnded(int tick, BattleWinner winner)
        {
            return new BattleEvent(tick, BattleEventType.FightEnded, winner: winner);
        }
    }
}
