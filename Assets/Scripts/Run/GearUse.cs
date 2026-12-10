using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// Whether a piece of gear does anything on a unit (GDD "Gear": every piece fits every unit, but one that does
    /// nothing is greyed on the card). Move power does nothing on a move with no amount (Guard, Flank); starting mana and
    /// the mana-only ability pieces (Bloodhorn, Mirror of Last Light) do nothing on a passive move. A "move fires" piece on a
    /// passive that acts at most once a fight is tagged "Once a fight".
    /// </summary>
    public static class GearUse
    {
        /// <summary>Why the whole piece does nothing on the unit: a piece with two buffs does nothing only when neither does (the first buff's reason is given).</summary>
        public static GearNoEffect NoEffectReason(GearPiece piece, UnitDefinition unit)
        {
            if (piece.Ability != null)
            {
                return ReasonFor(piece.Ability, unit);
            }

            GearNoEffect first = GearNoEffect.None;
            foreach (GearBuff buff in piece.Buffs)
            {
                GearNoEffect reason = ReasonFor(buff.Stat, unit);
                if (reason == GearNoEffect.None)
                {
                    return GearNoEffect.None;
                }

                if (first == GearNoEffect.None)
                {
                    first = reason;
                }
            }

            return first;
        }

        /// <summary>Why one buff does nothing on the unit.</summary>
        public static GearNoEffect ReasonFor(GearStat stat, UnitDefinition unit)
        {
            switch (stat)
            {
                case GearStat.MovePower:
                    return MoveHasAmount(unit) ? GearNoEffect.None : GearNoEffect.MoveHasNoAmount;
                case GearStat.StartingMana:
                    return IsPassive(unit) ? GearNoEffect.PassiveMove : GearNoEffect.None;
                default:
                    return GearNoEffect.None;
            }
        }

        /// <summary>Why an ability piece does nothing on the unit: one that only gives the wearer mana does nothing on a passive move.</summary>
        public static GearNoEffect ReasonFor(GearAbility ability, UnitDefinition unit)
        {
            bool onlyGivesMana = ability.Effect == GearEffect.GainHalfMana || ability.Effect == GearEffect.FillMana;
            return onlyGivesMana && IsPassive(unit) ? GearNoEffect.PassiveMove : GearNoEffect.None;
        }

        /// <summary>
        /// True when a "move fires" piece can fire at most once a fight on the unit: its passive acts once a fight (Rage, Death
        /// Ward, Rime Burst without Permafrost, a Flank's charge). A Shadow Flank's piece fires on its backstabs, not its charge.
        /// </summary>
        public static bool FiresOnceAFight(GearAbility ability, UnitDefinition unit)
        {
            if (ability.Trigger != GearTrigger.MoveFires || !IsPassive(unit))
            {
                return false;
            }

            UnitPassive passive = unit.Passive;
            if (PassiveFamily.Backstabs(passive))
            {
                return false;
            }

            return PassiveFamily.Rages(passive) || PassiveFamily.Wards(passive) || PassiveFamily.Charges(passive)
                || (PassiveFamily.Bursts(passive) && !PassiveFamily.BurstsForEachEnemy(passive));
        }

        /// <summary>A unit without a cast ability has a passive move (or none): it never uses mana.</summary>
        private static bool IsPassive(UnitDefinition unit)
        {
            return unit.Ability == null;
        }

        /// <summary>Whether the unit's move carries a number move power raises: a damage, heal, shield, poison or arc effect of its cast, or a passive's amount (Thorns, Death Ward).</summary>
        private static bool MoveHasAmount(UnitDefinition unit)
        {
            if (unit.Ability == null)
            {
                return unit.PassiveAmount > 0;
            }

            foreach (AbilityEffect effect in unit.Ability.Effects)
            {
                switch (effect.Kind)
                {
                    case AbilityEffectKind.Damage:
                    case AbilityEffectKind.Heal:
                    case AbilityEffectKind.Shield:
                    case AbilityEffectKind.Poison:
                    case AbilityEffectKind.Arc:
                        return true;
                }
            }

            return false;
        }
    }
}
