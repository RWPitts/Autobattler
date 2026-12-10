namespace Autobattler.Simulation
{
    /// <summary>
    /// What a basic attack's passive adds once the attack is queued: a backstab's healing cut, mana cut and ambush stun, Suppress's root and
    /// Knockback Shot's push on an enemy in its team's back row, a Piercing Shot's hit on the enemy behind the target, and an
    /// Execute's finishing blow.
    /// </summary>
    internal static class AttackPassives
    {
        /// <summary>True when a Backstab's attack hits a target that is attacking some other unit.</summary>
        public static bool IsBackstab(BattleUnit attacker, BattleUnit target)
        {
            return PassiveFamily.Backstabs(attacker.Definition.Passive) && target.Target != null && target.Target != attacker;
        }

        /// <summary>True when a Blood Frenzy's attack ignores half the target's armor: it is raging.</summary>
        public static bool HalvesArmor(BattleUnit attacker)
        {
            return PassiveFamily.PiercesArmorWhileRaging(attacker.Definition.Passive) && attacker.IsEnraged;
        }

        public static void Apply(BattleState state, PendingEffects pending, BattleUnit attacker, BattleUnit target, bool isBackstab, bool isCrit)
        {
            UnitPassive passive = attacker.Definition.Passive;
            if (isBackstab)
            {
                Backstab(state, pending, attacker, target);
            }

            if (passive == UnitPassive.Suppress && BackRowWatch.IsInBackRow(attacker.Team, target.Cell))
            {
                pending.AddStatus(attacker, target, StatusKind.Root, SimulationRules.SUPPRESS_ROOT_TICKS);
            }

            if (passive == UnitPassive.KnockbackShot && BackRowWatch.IsInBackRow(attacker.Team, target.Cell))
            {
                pending.AddPush(attacker, target);
            }

            if (IsExecute(attacker, target))
            {
                pending.AddExecute(attacker, target);
            }

            if (passive == UnitPassive.PiercingShot)
            {
                Pierce(state, pending, attacker, target, isCrit);
            }
        }

        /// <summary>
        /// A Gutting Strike halves the target's healing for a while (a Festering Wound also every enemy next to it); an Ambush
        /// Strike's first backstab each fight stuns the target; a Mana Cut's backstab empties the target's mana.
        /// </summary>
        private static void Backstab(BattleState state, PendingEffects pending, BattleUnit attacker, BattleUnit target)
        {
            UnitPassive passive = attacker.Definition.Passive;
            if (PassiveFamily.CutsHealing(passive))
            {
                foreach (BattleUnit unit in state.Units)
                {
                    bool isReached = unit == target || (passive == UnitPassive.FesteringWound && unit.Team == target.Team && BattleGrid.Distance(unit.Cell, target.Cell) <= 1);
                    if (isReached && unit.IsAlive)
                    {
                        unit.CutHealing(state.Tick, SimulationRules.HEALING_CUT_TICKS);
                    }
                }
            }

            if (passive == UnitPassive.ManaCut)
            {
                pending.AddManaDrain(attacker, target);
            }

            if (passive == UnitPassive.AmbushStrike && !attacker.PassiveSpent)
            {
                attacker.PassiveSpent = true;
                pending.AddStatus(attacker, target, StatusKind.Stun, SimulationRules.PASSIVE_STUN_TICKS);
            }
        }

        /// <summary>True when an Execute shoots an enemy in its own lane below 15% of its max HP (integer math).</summary>
        public static bool IsExecute(BattleUnit attacker, BattleUnit target)
        {
            return attacker.Definition.Passive == UnitPassive.Execute && target.Cell.Column == attacker.Cell.Column
                   && target.Hp * 100 < target.MaxHp * SimulationRules.EXECUTE_BELOW_PERCENT;
        }

        /// <summary>The enemy behind the target in its lane takes the shot too, with its own Deadeye double damage below 30% HP.</summary>
        private static void Pierce(BattleState state, PendingEffects pending, BattleUnit attacker, BattleUnit target, bool isCrit)
        {
            BattleUnit behind = Targeting.FindBehindInLane(state, attacker, target);
            if (behind == null)
            {
                return;
            }

            bool isExecute = PassiveRules.IsDeadeyeExecute(attacker, behind);
            int damage = isExecute ? attacker.AttackDamage * SimulationRules.DEADEYE_MULTIPLIER : attacker.AttackDamage;
            pending.AddDamage(attacker, behind, damage, attacker.Definition.AttackDamageType, isCrit, isBasicAttack: true, isExecute: isExecute);
        }
    }
}
