namespace Autobattler.Simulation
{
    internal enum IntentKind
    {
        None,
        Move,
        Attack,
        Cast,

        /// <summary>A step of a Raider's opening charge: it moves like Move but on the charge's own pace.</summary>
        Charge
    }

    /// <summary>What one unit decided to do this tick, from the start-of-tick snapshot.</summary>
    internal struct UnitIntent
    {
        public IntentKind Kind { get; private set; }

        /// <summary>The unit attacked or the target the ability is cast on.</summary>
        public BattleUnit Target { get; private set; }

        /// <summary>True when the intent changes the unit's cell: a step, or a leap that lands elsewhere.</summary>
        public bool HasDestination { get; private set; }

        public Cell Destination { get; private set; }

        /// <summary>Set when another unit wants the same destination: neither of them moves.</summary>
        public bool IsBlocked { get; private set; }

        public static UnitIntent Attack(BattleUnit target)
        {
            return new UnitIntent { Kind = IntentKind.Attack, Target = target };
        }

        public static UnitIntent Move(Cell destination)
        {
            return new UnitIntent { Kind = IntentKind.Move, HasDestination = true, Destination = destination };
        }

        public static UnitIntent Charge(Cell destination)
        {
            return new UnitIntent { Kind = IntentKind.Charge, HasDestination = true, Destination = destination };
        }

        public static UnitIntent Cast(BattleUnit target)
        {
            return new UnitIntent { Kind = IntentKind.Cast, Target = target };
        }

        public static UnitIntent CastWithLeap(BattleUnit target, Cell landing)
        {
            return new UnitIntent { Kind = IntentKind.Cast, Target = target, HasDestination = true, Destination = landing };
        }

        public void MarkBlocked()
        {
            IsBlocked = true;
        }
    }
}
