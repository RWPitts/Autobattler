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
        ShieldApplied,
        ShieldEnded,
        Guarded,
        Saved,
        RageStarted,
        RageEnded,
        PoisonApplied,
        PoisonEnded,
        Summoned,
        ChargeStarted,
        ChargeEnded,
        Pickpocketed,
        Died,
        FightEnded,
        GearFired,
        ManaChanged,
        BurnApplied,
        BurnEnded,
        SuddenDeath,
        HitIgnored,
        TrapSet,
        TrapSprung,
        Regrew,
        Dominated,
        DominateEnded,
        CapstoneFired,
        CellFireLit,
        CellFireEnded,
        Cleansed
    }

    /// <summary>
    /// One thing that happened in a fight. Which fields are filled depends on the type:
    /// <list type="bullet">
    /// <item>Moved: UnitId, From, To (also used for a leap's landing). Amount is the ticks a Raider's charge step takes, 0 for any other move. IsForced marks a push or the swapped target of a swap: the unit did not choose to move.
    /// IsTeleport marks a Blink: the unit vanished and reappeared on To, with no leap between.</item>
    /// <item>Attacked: UnitId attacks OtherUnitId.</item>
    /// <item>Damaged: UnitId takes Amount from OtherUnitId (IsCrit, IsBackstab, DamageType). Absorbed of it went into the
    /// unit's shield, so the HP lost is Amount - Absorbed. IsThorns marks the damage a Thorns unit returns to a melee attacker, IsExecute
    /// the double damage of a Deadeye on a target below 30% HP, IsPoison a poison pulse and IsBurn a burn pulse (neither is a hit: no mana, no Guard,
    /// no Thorns). IsShared marks the half of a Cursed unit's damage a Curse Link passes on: not a hit either.</item>
    /// <item>Cast: UnitId casts its ability on OtherUnitId.</item>
    /// <item>Healed: UnitId is healed for Amount by OtherUnitId (the HP actually restored).</item>
    /// <item>StatusApplied: UnitId gets Status (stun, root, freeze, hex, wither, haste, chill, charm, speed burst, curse or stealth) for Amount ticks from OtherUnitId.</item>
    /// <item>StatusEnded: Status wears off UnitId.</item>
    /// <item>ShieldApplied: UnitId gets a shield of Amount from OtherUnitId.</item>
    /// <item>ShieldEnded: the shield fades from UnitId with Amount of it unspent (a shield used up by hits ends with no event).</item>
    /// <item>Guarded: UnitId, a Guard, takes Amount of the hit aimed at OtherUnitId. The two Damaged events of the split come first.</item>
    /// <item>Saved: UnitId would have fallen and lives at 1 HP, healed by Amount (HP restored) from OtherUnitId's Death Ward
    /// (OtherUnitId is UnitId itself for an Undying Rage, which heals nothing).</item>
    /// <item>RageStarted, RageEnded: UnitId starts or stops raging: it drops below half HP or climbs back, a War Cry next to it
    /// starts or stops, or a Blood Bond's timed rage starts or runs out.</item>
    /// <item>PoisonApplied: UnitId is poisoned by OtherUnitId for Amount ticks (a poison already on it is replaced). Each pulse is a
    /// Damaged event with IsPoison, from the poisoner; PoisonEnded: the poison wears off UnitId (a unit that dies ends it with no event).</item>
    /// <item>Summoned: UnitId is a new unit (a treant) that OtherUnitId grew on the cell To, with Amount max HP. Its id comes after every
    /// unit placed before the fight. A cast that finds no empty cell grows nothing and has no Summoned event. IsThornbush marks the
    /// thornbush a fallen Druid leaves on its own cell (OtherUnitId is the Druid): a blocker that never acts.</item>
    /// <item>ChargeStarted: UnitId (a Raider) starts its charge from From toward To, the cell it means to stop on, taking Amount ticks per
    /// step. Each step of it is a Moved event with Amount set to those ticks.</item>
    /// <item>ChargeEnded: UnitId's charge is over, on the cell To (it arrived, or something stood in its way).</item>
    /// <item>Pickpocketed: UnitId (a Cutpurse) lands the killing blow on OtherUnitId, or a Gang Up's ally does, and steals Amount gold. It is told for either team;
    /// only a player's Cutpurse pays the player.</item>
    /// <item>Died: UnitId dies.</item>
    /// <item>FightEnded: Winner.</item>
    /// <item>GearFired: an ability gear piece on UnitId fires. Amount is the piece's slot index in the unit's gear; OtherUnitId is the
    /// unit the effect acts on besides the wearer (the drained, hexed, withered or pushed target, the ally given mana, the enemy an arc
    /// jumps to), NO_UNIT for an effect on the wearer alone or on several units (a burn, a haste). For an arc, From is the target's cell
    /// and To the cell of the enemy it jumps to; From and To are unused otherwise. Its effect follows: a ManaChanged at once; a shield,
    /// status, push, arc damage or burn queued for the next tick.</item>
    /// <item>ManaChanged: UnitId's mana is now Amount, set by gear (a Mana Vial's starting mana at tick 0, or an ability piece's gain,
    /// drain or fill) or emptied by a Snatch. Mana from attacking, being hit and casting is not told; the display repeats those rules.</item>
    /// <item>BurnApplied: UnitId is burned by OtherUnitId for Amount ticks (a burn already on it is replaced; a poison stays). Each pulse is a
    /// Damaged event with IsBurn, from the burner; BurnEnded: the burn wears off UnitId (a unit that dies ends it with no event).</item>
    /// <item>SuddenDeath: UnitId loses Amount HP to sudden death (no source: OtherUnitId is NO_UNIT). Each pulse, once a second from
    /// <see cref="SimulationRules.SUDDEN_DEATH_START_TICKS"/>, gives one to every living unit, in unit id order, after the tick's damage
    /// and healing; <see cref="SimulationRules.SuddenDeathPercent"/> of the event's tick is the pulse's share of max HP. It ignores
    /// shields (nothing is absorbed) and is not a hit.</item>
    /// <item>HitIgnored: UnitId, a Feyborn unit, ignores the hit OtherUnitId aimed at it (its first of the fight): no damage, no Guard, nothing the hit would set off.</item>
    /// <item>TrapSet: UnitId, a Snares Ranger, sets a trap on the cell To at the start of the fight.</item>
    /// <item>TrapSprung: UnitId, an enemy of the trap's Ranger OtherUnitId, steps on its trap on the cell To; the trap is gone. The root follows
    /// as a StatusApplied unless UnitId is immune. Both come as the unit arrives, before that move's Moved event.</item>
    /// <item>Regrew: UnitId, a fallen Regrowth Druid, grows back from its thornbush OtherUnitId on the cell To, at Amount HP, with no mana,
    /// statuses or shield. The thornbush is gone (it has no Died event).</item>
    /// <item>Dominated: UnitId fights for OtherUnitId's side (a Dominate Warlock's) for Amount ticks; a refresh is told again.
    /// DominateEnded: UnitId fights for its own team again (a unit that dies ends it with no event).</item>
    /// <item>CapstoneFired: UnitId's capstone (<see cref="Capstone"/>, stored in Amount) does something; OtherUnitId is the unit it
    /// acted on (the saved, blocked, dominated, attacked or leapt-at unit, the Cursed unit whose damage was shared, the fallen enemy),
    /// NO_UNIT when none. It comes right before the events it explains, on the same tick.</item>
    /// <item>CellFireLit: UnitId, whose move (a Fireball's family) lit it, sets the cell To burning for Amount ticks, on UnitId's side at the
    /// cast; lighting a cell that already burns for that side refreshes it, so it is told again. It comes after the tick's damage. An enemy that
    /// stands on it (or steps on it) and isn't Burning starts Burning: a BurnApplied from UnitId. It outlives UnitId. CellFireEnded: the
    /// fire UnitId lit on the cell To burns out (the fire of the other side on the same cell, if any, burns on).</item>
    /// <item>Cleansed: a cleanse (Mend's, or Cleansing Halo's) from OtherUnitId freed UnitId of at least one effect (stun, root, freeze or poison, each
    /// with its own ended event just before this one). Told once per cleanse that removed something; a cleanse that finds nothing to remove, and a
    /// status that simply runs out, have no Cleansed event.</item>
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
            int absorbed = 0,
            bool isThorns = false,
            bool isExecute = false,
            bool isPoison = false,
            bool isBurn = false,
            bool isThornbush = false,
            bool isForced = false,
            bool isShared = false,
            bool isTeleport = false,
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
            Absorbed = absorbed;
            IsThorns = isThorns;
            IsExecute = isExecute;
            IsPoison = isPoison;
            IsBurn = isBurn;
            IsThornbush = isThornbush;
            IsForced = isForced;
            IsShared = isShared;
            IsTeleport = isTeleport;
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

        /// <summary>Damaged only: the part of Amount the victim's shield took.</summary>
        public int Absorbed { get; }

        /// <summary>Damaged only: the damage a Thorns unit returns to the melee attacker whose basic attack hit it.</summary>
        public bool IsThorns { get; }

        /// <summary>Damaged only: a Deadeye's basic attack on a target below 30% of its max HP, which dealt double damage.</summary>
        public bool IsExecute { get; }

        /// <summary>Damaged only: one pulse of a poison. It is not a hit.</summary>
        public bool IsPoison { get; }

        /// <summary>Damaged only: one pulse of a burn. It is not a hit.</summary>
        public bool IsBurn { get; }

        /// <summary>Damaged only: a poison or burn pulse, which is not a hit (no mana, no Guard, no Thorns).</summary>
        public bool IsPulse => IsPoison || IsBurn;

        /// <summary>Damaged only: a Curse Link's share of another Cursed unit's damage, which is not a hit (no mana, no Guard, no Thorns).</summary>
        public bool IsShared { get; }

        /// <summary>Summoned only: a Druid's thornbush, not its summoner's own summon.</summary>
        public bool IsThornbush { get; }

        /// <summary>Moved only: a push, or the target's half of a swap. The unit was moved; it did not step there itself.</summary>
        public bool IsForced { get; }

        /// <summary>Moved only: a Blink's teleport, not a step or a leap.</summary>
        public bool IsTeleport { get; }

        /// <summary>CapstoneFired only: the capstone that fired.</summary>
        public ClassCapstone Capstone => (ClassCapstone)Amount;

        public DamageType DamageType { get; }
        public StatusKind Status { get; }
        public Cell From { get; }
        public Cell To { get; }
        public BattleWinner Winner { get; }

        internal static BattleEvent Moved(int tick, int unitId, Cell fromCell, Cell toCell, int chargeStepTicks = 0, bool isForced = false, bool isTeleport = false)
        {
            return new BattleEvent(tick, BattleEventType.Moved, unitId, amount: chargeStepTicks, isForced: isForced, isTeleport: isTeleport, fromCell: fromCell,
                toCell: toCell);
        }

        internal static BattleEvent Attacked(int tick, int unitId, int targetId)
        {
            return new BattleEvent(tick, BattleEventType.Attacked, unitId, targetId);
        }

        internal static BattleEvent Damaged(int tick, int unitId, int sourceId, int amount, bool isCrit, DamageType damageType, bool isBackstab = false, int absorbed = 0,
            bool isThorns = false, bool isExecute = false, bool isPoison = false, bool isBurn = false, bool isShared = false)
        {
            return new BattleEvent(tick, BattleEventType.Damaged, unitId, sourceId, amount, isCrit, damageType, isBackstab: isBackstab, absorbed: absorbed,
                isThorns: isThorns, isExecute: isExecute, isPoison: isPoison, isBurn: isBurn, isShared: isShared);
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

        internal static BattleEvent ShieldApplied(int tick, int unitId, int sourceId, int amount)
        {
            return new BattleEvent(tick, BattleEventType.ShieldApplied, unitId, sourceId, amount);
        }

        internal static BattleEvent ShieldEnded(int tick, int unitId, int unspent)
        {
            return new BattleEvent(tick, BattleEventType.ShieldEnded, unitId, amount: unspent);
        }

        internal static BattleEvent Guarded(int tick, int guardId, int allyId, int amount)
        {
            return new BattleEvent(tick, BattleEventType.Guarded, guardId, allyId, amount);
        }

        internal static BattleEvent Saved(int tick, int unitId, int wardId, int healed)
        {
            return new BattleEvent(tick, BattleEventType.Saved, unitId, wardId, healed);
        }

        internal static BattleEvent RageStarted(int tick, int unitId)
        {
            return new BattleEvent(tick, BattleEventType.RageStarted, unitId);
        }

        internal static BattleEvent RageEnded(int tick, int unitId)
        {
            return new BattleEvent(tick, BattleEventType.RageEnded, unitId);
        }

        internal static BattleEvent PoisonApplied(int tick, int unitId, int sourceId, int ticks)
        {
            return new BattleEvent(tick, BattleEventType.PoisonApplied, unitId, sourceId, ticks);
        }

        internal static BattleEvent PoisonEnded(int tick, int unitId)
        {
            return new BattleEvent(tick, BattleEventType.PoisonEnded, unitId);
        }

        internal static BattleEvent BurnApplied(int tick, int unitId, int sourceId, int ticks)
        {
            return new BattleEvent(tick, BattleEventType.BurnApplied, unitId, sourceId, ticks);
        }

        internal static BattleEvent BurnEnded(int tick, int unitId)
        {
            return new BattleEvent(tick, BattleEventType.BurnEnded, unitId);
        }

        internal static BattleEvent Summoned(int tick, int unitId, int summonerId, Cell cell, int maxHp, bool isThornbush = false)
        {
            return new BattleEvent(tick, BattleEventType.Summoned, unitId, summonerId, maxHp, isThornbush: isThornbush, fromCell: cell, toCell: cell);
        }

        internal static BattleEvent ChargeStarted(int tick, int unitId, Cell fromCell, Cell stopCell, int stepTicks)
        {
            return new BattleEvent(tick, BattleEventType.ChargeStarted, unitId, amount: stepTicks, fromCell: fromCell, toCell: stopCell);
        }

        internal static BattleEvent ChargeEnded(int tick, int unitId, Cell cell)
        {
            return new BattleEvent(tick, BattleEventType.ChargeEnded, unitId, fromCell: cell, toCell: cell);
        }

        internal static BattleEvent Pickpocketed(int tick, int thiefId, int victimId, int gold)
        {
            return new BattleEvent(tick, BattleEventType.Pickpocketed, thiefId, victimId, gold);
        }

        internal static BattleEvent Died(int tick, int unitId)
        {
            return new BattleEvent(tick, BattleEventType.Died, unitId);
        }

        internal static BattleEvent FightEnded(int tick, BattleWinner winner)
        {
            return new BattleEvent(tick, BattleEventType.FightEnded, winner: winner);
        }

        /// <summary>A piece fired; <paramref name="fromCell"/> and <paramref name="toCell"/> are an arc's jump, default otherwise.</summary>
        internal static BattleEvent GearFired(int tick, int wearerId, int targetId, int slot, Cell fromCell = default, Cell toCell = default)
        {
            return new BattleEvent(tick, BattleEventType.GearFired, wearerId, targetId, slot, fromCell: fromCell, toCell: toCell);
        }

        internal static BattleEvent ManaChanged(int tick, int unitId, int mana)
        {
            return new BattleEvent(tick, BattleEventType.ManaChanged, unitId, amount: mana);
        }

        internal static BattleEvent SuddenDeath(int tick, int unitId, int hpLost)
        {
            return new BattleEvent(tick, BattleEventType.SuddenDeath, unitId, amount: hpLost);
        }

        internal static BattleEvent HitIgnored(int tick, int unitId, int sourceId)
        {
            return new BattleEvent(tick, BattleEventType.HitIgnored, unitId, sourceId);
        }

        internal static BattleEvent TrapSet(int tick, int rangerId, Cell cell)
        {
            return new BattleEvent(tick, BattleEventType.TrapSet, rangerId, fromCell: cell, toCell: cell);
        }

        internal static BattleEvent TrapSprung(int tick, int unitId, int rangerId, Cell cell)
        {
            return new BattleEvent(tick, BattleEventType.TrapSprung, unitId, rangerId, fromCell: cell, toCell: cell);
        }

        internal static BattleEvent Regrew(int tick, int druidId, int thornbushId, Cell cell, int hp)
        {
            return new BattleEvent(tick, BattleEventType.Regrew, druidId, thornbushId, hp, fromCell: cell, toCell: cell);
        }

        internal static BattleEvent Dominated(int tick, int unitId, int warlockId, int ticks)
        {
            return new BattleEvent(tick, BattleEventType.Dominated, unitId, warlockId, ticks);
        }

        internal static BattleEvent DominateEnded(int tick, int unitId)
        {
            return new BattleEvent(tick, BattleEventType.DominateEnded, unitId);
        }

        internal static BattleEvent CellFireLit(int tick, int unitId, Cell cell, int ticks)
        {
            return new BattleEvent(tick, BattleEventType.CellFireLit, unitId, amount: ticks, fromCell: cell, toCell: cell);
        }

        internal static BattleEvent CellFireEnded(int tick, int unitId, Cell cell)
        {
            return new BattleEvent(tick, BattleEventType.CellFireEnded, unitId, fromCell: cell, toCell: cell);
        }

        internal static BattleEvent Cleansed(int tick, int unitId, int sourceId)
        {
            return new BattleEvent(tick, BattleEventType.Cleansed, unitId, sourceId);
        }

        internal static BattleEvent CapstoneFired(int tick, int unitId, int otherUnitId, ClassCapstone capstone)
        {
            return new BattleEvent(tick, BattleEventType.CapstoneFired, unitId, otherUnitId, (int)capstone);
        }
    }
}
