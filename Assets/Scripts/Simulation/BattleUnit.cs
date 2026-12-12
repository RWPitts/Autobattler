using System;
using System.Collections.Generic;

namespace Autobattler.Simulation
{
    /// <summary>The live state of one unit during a fight.</summary>
    internal sealed class BattleUnit
    {
        public BattleUnit(int id, Team team, UnitPlacement placement, BattleUnit summoner = null)
        {
            Id = id;
            HomeTeam = team;
            Team = team;
            Summoner = summoner;
            Definition = placement.Definition;
            Rank = placement.Rank;
            Cell = placement.Cell;
            Ability = Definition.Ability;
            Capstone = placement.Capstone;
            SecondCapstone = placement.SecondCapstone;
            AscendedClass = placement.AscendedClass;
            CapstoneUnit = placement.CapstoneUnit;
            IsBoss = placement.IsBoss;
            gear = new GearBonuses(placement.Gear);
            GearSlots = GearSlot.ListFor(placement.Gear);

            MaxHp = gear.RaiseByPercent(ScaleByRank(Definition.MaxHp), GearStat.MaxHp);
            AttackDamage = gear.RaiseByPercent(ScaleByRank(Definition.AttackDamage), GearStat.AttackDamage);
            Hp = placement.StartsAtHalfHp ? Math.Max(1, MaxHp / 2) : MaxHp;
            IsAlive = true;

            BaseAttackInterval = Math.Max(1, (int)((long)Definition.AttackInterval * 100 / (100 + gear.Get(GearStat.AttackSpeed))));
            CritEvery = GearedCritEvery(Definition.CritEvery, gear.Get(GearStat.CritSooner));
            AttackCooldown = BaseAttackInterval / 2;
            AddMana(gear.Get(GearStat.StartingMana));
        }

        private readonly GearBonuses gear;

        public int Id { get; }

        /// <summary>The side it was placed on: the fight's end, its result and the units it grows count it here, whatever side it fights for.</summary>
        public Team HomeTeam { get; }

        /// <summary>The side it fights for now: its home team, or a Dominate Warlock's side for a while (see <see cref="Dominate"/>). Every ally and enemy rule reads this.</summary>
        public Team Team { get; private set; }

        /// <summary>The last tick a Dominate holds it on another side; -1 while it fights for its home team.</summary>
        public int DominatedLastTick { get; private set; } = -1;

        /// <summary>True while a Dominate has it fighting for the other side.</summary>
        public bool IsDominated => Team != HomeTeam;

        /// <summary>The unit that grew this one (a treant's Grove Keeper); null for a unit placed before the fight.</summary>
        public BattleUnit Summoner { get; }

        public UnitDefinition Definition { get; }
        public int Rank { get; }
        public AbilityDefinition Ability { get; }

        /// <summary>The level-20 capstone it fights with; None for a unit without one and for every unit grown in the fight.</summary>
        public ClassCapstone Capstone { get; }

        /// <summary>A Legend's other class capstone, on beside <see cref="Capstone"/>; None for every other unit.</summary>
        public ClassCapstone SecondCapstone { get; }

        /// <summary>The other class whose rule an ascended unit also has (see <see cref="ClassIds"/>); <see cref="UnitDefinition.NO_CLASS"/> for none.</summary>
        public int AscendedClass { get; }

        /// <summary>Whether either of its capstones is <paramref name="capstone"/>.</summary>
        public bool HasCapstone(ClassCapstone capstone)
        {
            return Capstone == capstone || SecondCapstone == capstone;
        }

        /// <summary>The unit its capstone grows when its own move grows none (Wild Growth's treant); null for none.</summary>
        public UnitDefinition CapstoneUnit { get; }

        /// <summary>A boss: a Dominate holds it for less time.</summary>
        public bool IsBoss { get; }

        /// <summary>The target of this tick's cast that its Dominate takes when the tick's statuses land; null otherwise (see <see cref="Dominate"/>).</summary>
        public BattleUnit DominateTarget { get; set; }

        /// <summary>True once its once-a-fight capstone has acted (Last Stand, Regrowth).</summary>
        public bool CapstoneSpent { get; set; }

        /// <summary>The first tick its capstone may act again: Blink's wait, Wild Growth's timer.</summary>
        public int CapstoneReadyTick { get; set; }

        /// <summary>Bloodlust's count of the enemies that have fallen next to it.</summary>
        public int CapstoneStacks { get; set; }

        /// <summary>The ids of the units its Wild Growth has grown.</summary>
        public List<int> CapstoneGrown { get; } = new List<int>();

        /// <summary>The thornbush a fallen Regrowth Druid may grow back from; <see cref="BattleEvent.NO_UNIT"/> while it waits on none.</summary>
        public int RegrowthBushId { get; set; } = BattleEvent.NO_UNIT;

        /// <summary>The first tick a waiting Regrowth Druid may grow back from its thornbush.</summary>
        public int RegrowthReadyTick { get; set; }

        /// <summary>True while the mana a Twin Cast refilled waits to be spent, so that next cast is the half-power second firing.</summary>
        public bool IsTwinCastReady { get; set; }

        /// <summary>The tick a Twin Cast Rime Burst fires its half-power second burst; -1 when none is waiting.</summary>
        public int TwinBurstTick { get; set; } = -1;

        /// <summary>The Challenge Paladin that taunted it last; it holds while the Taunt status lasts (see <see cref="Challenge"/>). Null while never taunted.</summary>
        public BattleUnit Taunter { get; set; }

        /// <summary>True from a Shadow Step's killing blow until it leaps, after the tick's deaths.</summary>
        public bool IsShadowStepReady { get; set; }

        /// <summary>Max HP and attack damage at this unit's rank, raised by its gear.</summary>
        public int MaxHp { get; }

        public int AttackDamage { get; }

        /// <summary>Ticks between basic attacks when not enraged: the definition's, sped up by its gear.</summary>
        public int BaseAttackInterval { get; }

        /// <summary>Every how many basic attacks it crits (0 = never), after its gear.</summary>
        public int CritEvery { get; }

        /// <summary>The percent of the damage it deals that heals it back.</summary>
        public int LifestealPercent => gear.Get(GearStat.Lifesteal);

        /// <summary>Its ability gear pieces, each with its own cooldown (see <see cref="GearTriggers"/>); empty without any.</summary>
        public IReadOnlyList<GearSlot> GearSlots { get; }

        /// <summary>The unit whose damage dropped it to 0 HP or below, set once; null while it has never dropped.</summary>
        public BattleUnit KilledBy { get; set; }

        public StatusEffects Status { get; } = new StatusEffects();

        public Cell Cell { get; set; }

        /// <summary>Can drop to 0 or below during a tick; the unit only dies when deaths resolve.</summary>
        public int Hp { get; set; }

        public bool IsAlive { get; private set; }
        public int Mana { get; private set; }
        public int AttackCooldown { get; set; }
        public int MoveCooldown { get; set; }
        public int BasicAttackCount { get; set; }
        public BattleUnit Target { get; set; }

        /// <summary>Damage the shield still absorbs; it takes hits before HP does.</summary>
        public int Shield { get; private set; }

        /// <summary>The tick at whose end the shield fades.</summary>
        public int ShieldFadesTick { get; private set; }

        /// <summary>The unit that gave the shield last; null while it has never had one. A shield's rider (see <see cref="AbilityRider"/>) is its giver's.</summary>
        public BattleUnit ShieldGiver { get; private set; }

        /// <summary>True once the current shield's once-per-shield rider has acted (Blinding Light's charm); a new shield resets it.</summary>
        public bool ShieldRiderSpent { get; set; }

        /// <summary>
        /// True once this unit's once-a-fight passive has been spent (Death Ward, Rime Burst, Undying Rage, Entwine, Ambush
        /// Strike, Sack); a unit without one never sets it.
        /// </summary>
        public bool PassiveSpent { get; set; }

        /// <summary>
        /// The units its passive has already acted on once: Permafrost's enemies next to it, Trample's trampled enemies, Martyr's
        /// Grace's saved allies, the enemies in its back row an Intercept has answered.
        /// </summary>
        public HashSet<int> PassiveSeen { get; } = new HashSet<int>();

        /// <summary>The first tick its passive may act again, for an Intercept's wait between steps.</summary>
        public int PassiveReadyTick { get; set; }

        /// <summary>A Snaring Thicket's count, per enemy id, of the times that enemy has set off its Thorns since its last root.</summary>
        public Dictionary<int, int> ThornsSetOffCounts { get; } = new Dictionary<int, int>();

        /// <summary>True once a Feyborn unit has ignored its one hit of the fight (see <see cref="FeybornGlamour"/>).</summary>
        public bool HitIgnoreSpent { get; set; }

        /// <summary>The Chills that have landed on it since it was last free of Chill or frozen by Frostborn (4) (see <see cref="FrostbornChill"/>).</summary>
        public int ChillsInARow { get; set; }

        /// <summary>The enemies it has made a basic attack on, for a Rogue's first-attack crit (see <see cref="RogueAmbush"/>).</summary>
        public HashSet<int> AttackedTargets { get; } = new HashSet<int>();

        /// <summary>The Warlock whose Curse is on it, or was last; null while it has never been Cursed (see <see cref="WarlockCurse"/>).</summary>
        public BattleUnit Curser { get; set; }

        /// <summary>A blocker (a Druid's thornbush) never moves, attacks or gains mana; it only stands in the way and can be hit.</summary>
        public bool IsBlocker { get; set; }

        /// <summary>Cells added to the definition's attack range (the Ranger upgrade, see <see cref="RangerAim"/>).</summary>
        public int RangeBonus { get; set; }

        /// <summary>
        /// Chebyshev range in cells it attacks and casts from: the definition's, plus any bonus; with Eagle Eye, the whole board. Melee
        /// is still the definition's range of 1.
        /// </summary>
        public int AttackRange => HasCapstone(ClassCapstone.EagleEye) ? SimulationRules.EAGLE_EYE_RANGE : NormalAttackRange;

        /// <summary>The range without Eagle Eye: the unit's own, plus any bonus.</summary>
        public int NormalAttackRange => Definition.AttackRange + RangeBonus;

        /// <summary>The hits it has landed, for a Snatch or Light Fingers.</summary>
        public int PassiveHitCount { get; set; }

        /// <summary>The enemy a Raid the Camp went for when its charge ended, for Sack's stun; null otherwise.</summary>
        public BattleUnit RaidTarget { get; set; }

        /// <summary>The last tick a Shatter's next hit on this frozen unit deals double damage; -1 when none is waiting.</summary>
        public int ShatterLastTick { get; set; } = -1;

        private int healingCutLastTick = -1;

        /// <summary>The enemies that have stood next to it, for its ability's trigger (see <see cref="CastTriggers"/>).</summary>
        public HashSet<int> AdjacentEnemiesSeen { get; } = new HashSet<int>();

        /// <summary>The enemies that have stood in its team's back row, for its ability's back-row trigger.</summary>
        public BackRowWatch BackRowWatch { get; } = new BackRowWatch();

        /// <summary>The target of this tick's recast-on-kill cast, watched until the tick's damage has landed; null otherwise.</summary>
        public BattleUnit RecastWatch { get; set; }

        /// <summary>True while the mana a kill refilled waits to be spent, so that next cast is the recast and does not recast.</summary>
        public bool IsRecastReady { get; set; }

        /// <summary>True once its HP has dropped below half this fight, for its ability's below-half-HP trigger (once a fight).</summary>
        public bool HasDroppedBelowHalfHp { get; set; }

        /// <summary>The poison on the unit: it pulses every POISON_PULSE_TICKS for POISON_TICKS, and halves the healing it receives meanwhile.</summary>
        public DamageOverTime Poison { get; } = new DamageOverTime(SimulationRules.POISON_TICKS, SimulationRules.POISON_PULSE_TICKS);

        /// <summary>The burn on the unit: it pulses every POISON_PULSE_TICKS for BURN_TICKS. Unlike poison it never cuts healing.</summary>
        public DamageOverTime Burn { get; } = new DamageOverTime(SimulationRules.BURN_TICKS, SimulationRules.POISON_PULSE_TICKS);

        /// <summary>The percent faster a Cleave makes this unit attack while <see cref="StatusKind.CleaveSpeed"/> lasts; a new Cleave replaces it.</summary>
        public int CleaveSpeedPercent { get; set; }

        /// <summary>True while a Raider is on its opening charge: it steps toward its stop cell instead of fighting.</summary>
        public bool IsCharging { get; private set; }

        /// <summary>True once the charge's first step has been taken and announced, so its end is announced too.</summary>
        public bool ChargeAnnounced { get; set; }

        /// <summary>The edge column the charge runs down, the forward rank it stops on, and the ticks each of its steps takes.</summary>
        public int ChargeColumn { get; private set; }

        public int ChargeStopRank { get; private set; }

        public int ChargeStepTicks { get; private set; }

        public void BeginCharge(int column, int stopRank, int stepTicks)
        {
            IsCharging = true;
            ChargeColumn = column;
            ChargeStopRank = stopRank;
            ChargeStepTicks = stepTicks;
        }

        public void EndCharge()
        {
            IsCharging = false;
        }

        /// <summary>The rage state last announced in the event list, so a change is reported once.</summary>
        public bool RageAnnounced { get; set; }

        /// <summary>Its own rage as last seen, so a War Cry is called once each time it starts.</summary>
        public bool OwnRageSeen { get; set; }

        /// <summary>The War Cry that made it rage: it rages for as long as that unit's own rage lasts. Null when none did.</summary>
        public BattleUnit RageGiver { get; set; }

        /// <summary>Ticks of rage left from a Blood Bond, counted down at the end of each tick.</summary>
        public int TimedRageTicks { get; set; }

        /// <summary>A Rage unit's own rage: below half HP, or while a Blood Bond's timed rage lasts.</summary>
        public bool HasOwnRage => PassiveFamily.Rages(Definition.Passive) && IsAlive && Hp > 0 && (Hp * 2 < MaxHp || TimedRageTicks > 0);

        /// <summary>A raging unit attacks twice as fast and heals from its basic attacks: its own rage, or a War Cry's while its giver rages.</summary>
        public bool IsEnraged => HasOwnRage || (IsAlive && Hp > 0 && RageGiver != null && RageGiver.HasOwnRage);

        /// <summary>
        /// Ticks between basic attacks at <paramref name="tick"/>: the geared base, sped up while hasted or by a Cleave, slowed while chilled, sped
        /// up during a speed burst, then halved while enraged.
        /// </summary>
        public int AttackIntervalAt(int tick)
        {
            int interval = BaseAttackInterval;
            if (Status.IsActive(StatusKind.Haste, tick))
            {
                interval = interval * 100 / (100 + SimulationRules.HASTE_PERCENT);
            }

            if (Status.IsActive(StatusKind.CleaveSpeed, tick))
            {
                interval = interval * 100 / (100 + CleaveSpeedPercent);
            }

            if (Status.IsActive(StatusKind.Chill, tick))
            {
                interval = interval * (100 + TraitRules.CHILL_SLOW_PERCENT) / 100;
            }

            interval = Math.Max(1, BurstAt(interval, tick));
            return IsEnraged ? Math.Max(1, interval / SimulationRules.RAGE_SPEED_FACTOR) : interval;
        }

        /// <summary>Ticks between ordinary steps at <paramref name="tick"/>: the definition's, sped up during a speed burst.</summary>
        public int MoveIntervalAt(int tick)
        {
            return Math.Max(1, BurstAt(Definition.MoveInterval, tick));
        }

        private int BurstAt(int interval, int tick)
        {
            return Status.IsActive(StatusKind.SpeedBurst, tick) ? interval * 100 / (100 + TraitRules.STORMBORN_BURST_PERCENT) : interval;
        }

        /// <summary>The passive's number at this unit's rank and move power (Thorns damage, Death Ward healing).</summary>
        public int PassiveAmount => MoveAmount(Definition.PassiveAmount);

        /// <summary>A cell the unit lost a contest for; its next path planning treats it as blocked.</summary>
        public Cell? BlockedCell { get; set; }

        /// <summary>Whether the unit has a mana bar: it has an ability and a bar size above 0. Only such a unit can gain mana.</summary>
        public bool HasManaBar => Ability != null && Definition.MaxMana > 0;

        public bool IsManaFull => HasManaBar && Mana >= Definition.MaxMana;

        /// <summary>Scales a rank 1 amount (HP, attack damage, ability damage or healing) to this unit's rank, rounding down.</summary>
        public int ScaleByRank(int rankOneAmount)
        {
            return SimulationRules.ScaleByRank(rankOneAmount, Rank);
        }

        /// <summary>A move's or passive's rank 1 amount at this unit's rank, raised by its gear's move power, rounding down.</summary>
        public int MoveAmount(int rankOneAmount)
        {
            return gear.RaiseByPercent(ScaleByRank(rankOneAmount), GearStat.MovePower);
        }

        /// <summary>Gains mana up to the bar's size; a mana-blocked unit gains none, and a mana-slowed one gains half (see <see cref="SimulationRules.SlowedMana"/>).</summary>
        public void GainMana(int amount, int tick)
        {
            if (!Status.IsActive(StatusKind.ManaBlock, tick))
            {
                AddMana(Status.IsActive(StatusKind.ManaSlow, tick) ? SimulationRules.SlowedMana(amount) : amount);
            }
        }

        private void AddMana(int amount)
        {
            if (!HasManaBar)
            {
                return;
            }

            Mana = Math.Min(Definition.MaxMana, Mana + amount);
        }

        /// <summary>Takes up to <paramref name="amount"/> mana away; mana never goes below 0.</summary>
        public void LoseMana(int amount)
        {
            Mana = Math.Max(0, Mana - amount);
        }

        /// <summary>The armor the unit fights with at <paramref name="tick"/>: its own plus its gear's, halved while it is hexed.</summary>
        public int ArmorAt(int tick)
        {
            return HexedAt(tick, Definition.Armor + gear.Get(GearStat.Armor));
        }

        /// <summary>The magic resist the unit fights with at <paramref name="tick"/>: its own plus its gear's, halved while it is hexed.</summary>
        public int MagicResistAt(int tick)
        {
            return HexedAt(tick, Definition.MagicResist + gear.Get(GearStat.MagicResist));
        }

        private int HexedAt(int tick, int resist)
        {
            return Status.IsHexed(tick) ? resist / SimulationRules.HEX_RESIST_DIVISOR : resist;
        }

        /// <summary>
        /// Without a Whetstone, the definition's crit interval. With one, that many attacks sooner (a unit that never crits
        /// counts from <see cref="SimulationRules.NEVER_CRIT_BASE"/>), but never below <see cref="SimulationRules.MIN_CRIT_EVERY"/>.
        /// </summary>
        private static int GearedCritEvery(int critEvery, int critSooner)
        {
            if (critSooner == 0)
            {
                return critEvery;
            }

            int baseEvery = critEvery == 0 ? SimulationRules.NEVER_CRIT_BASE : critEvery;
            return Math.Max(SimulationRules.MIN_CRIT_EVERY, baseEvery - critSooner);
        }

        /// <summary>Halves the healing it receives from <paramref name="tick"/> for <paramref name="ticks"/> more ticks; a cut already there is never shortened.</summary>
        public void CutHealing(int tick, int ticks)
        {
            healingCutLastTick = Math.Max(healingCutLastTick, tick + ticks);
        }

        /// <summary>True while it receives half healing (halved once, however many apply): poisoned, withered, or under a Gutting Strike's healing cut.</summary>
        public bool IsHealingCut(int tick)
        {
            return Poison.IsActive(tick) || Status.IsActive(StatusKind.Wither, tick) || tick <= healingCutLastTick;
        }

        /// <summary>Adds to the shield, made <paramref name="giver"/>'s, and gives it a fresh <see cref="SimulationRules.SHIELD_TICKS"/> to live from <paramref name="tick"/>.</summary>
        public void AddShield(int amount, int tick, BattleUnit giver)
        {
            ShieldGiver = giver;
            ShieldRiderSpent = false;
            Shield += amount;
            ShieldFadesTick = tick + SimulationRules.SHIELD_TICKS;
        }

        /// <summary>Takes up to <paramref name="damage"/> from the shield and returns how much it took.</summary>
        public int AbsorbWithShield(int damage)
        {
            int absorbed = Math.Min(Shield, damage);
            Shield -= absorbed;
            return absorbed;
        }

        /// <summary>Clears the shield and returns what was left of it.</summary>
        public int FadeShield()
        {
            int left = Shield;
            Shield = 0;
            return left;
        }

        public void ResetMana()
        {
            Mana = 0;
        }

        /// <summary>Fills the mana so it casts at its next action. Nothing happens to a unit with no ability or no mana bar, or a mana-blocked one; a mana slow does not halve a full fill.</summary>
        public void FillMana(int tick)
        {
            if (!Status.IsActive(StatusKind.ManaBlock, tick))
            {
                AddMana(Definition.MaxMana);
            }
        }

        public void MarkDead()
        {
            IsAlive = false;
        }

        /// <summary>
        /// Puts it on <paramref name="side"/> until the end of <paramref name="lastTick"/>, or back home when the side is its home team.
        /// It drops its target either way and picks a new one by the normal rules.
        /// </summary>
        public void SwitchSide(Team side, int lastTick)
        {
            Team = side;
            DominatedLastTick = side == HomeTeam ? -1 : lastTick;
            Target = null;
        }

        /// <summary>
        /// A fallen unit comes back on <paramref name="cell"/> at <paramref name="hp"/>, for its home team, with no mana, statuses, poison,
        /// burn, shield or target. The grid places it; the caller does that.
        /// </summary>
        public void Revive(Cell cell, int hp, int tick)
        {
            IsAlive = true;
            Cell = cell;
            Hp = hp;
            Mana = 0;
            Shield = 0;
            Target = null;
            Taunter = null;
            KilledBy = null;
            Status.Clear();
            Poison.End(tick);
            Burn.End(tick);
            SwitchSide(HomeTeam, -1);
        }
    }
}
