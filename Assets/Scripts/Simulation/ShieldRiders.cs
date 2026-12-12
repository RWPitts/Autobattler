namespace Autobattler.Simulation
{
    /// <summary>
    /// The riders that act while a shield holds (see <see cref="AbilityRider"/>): a shield's rider is its giver's move's. Steadfast
    /// Line makes the holder immune, Spear Wall gives it Thorns, Blinding Light charms the first enemy to hit it, and Cleansing
    /// Halo cleanses each ally as its shield lands.
    /// </summary>
    internal static class ShieldRiders
    {
        /// <summary>The rider of the shield the unit holds now; None while it holds none.</summary>
        public static AbilityRider Held(BattleUnit unit)
        {
            AbilityDefinition giverMove = unit.Shield > 0 ? unit.ShieldGiver?.Ability : null;
            return giverMove?.Rider ?? AbilityRider.None;
        }

        /// <summary>The immunity a Steadfast Line shield gives while it holds.</summary>
        public static Immunity ImmunityHeld(BattleUnit unit)
        {
            return Held(unit) == AbilityRider.ShieldImmunity ? (Immunity)unit.ShieldGiver.Ability.RiderAmount : Immunity.None;
        }

        /// <summary>The Thorns damage a Spear Wall shield gives: the Druid thornbush's, at its giver's rank and move power.</summary>
        public static int ThornsOf(BattleUnit giver)
        {
            return giver.MoveAmount(TraitRules.DRUID_THORNBUSH_THORNS);
        }

        /// <summary>A shield from <paramref name="giver"/> just landed on <paramref name="target"/>: Cleansing Halo cleanses it.</summary>
        public static void OnShieldLanded(BattleState state, BattleUnit giver, BattleUnit target)
        {
            if (giver.Ability != null && giver.Ability.Rider == AbilityRider.ShieldCleanse)
            {
                Cleanse.Apply(state, giver, target);
            }
        }

        /// <summary>
        /// An enemy hit <paramref name="victim"/>, which held a shield with <paramref name="heldRider"/> as the hit landed: a
        /// Blinding Light shield charms the attacker, once per shield. The charm lands with the tick's statuses.
        /// </summary>
        public static void AfterHit(PendingEffects pending, BattleUnit source, BattleUnit victim, AbilityRider heldRider)
        {
            if (heldRider != AbilityRider.ShieldCharm || victim.ShieldRiderSpent || source.Team == victim.Team)
            {
                return;
            }

            victim.ShieldRiderSpent = true;
            BattleUnit giver = victim.ShieldGiver;
            pending.AddStatus(giver, source, StatusKind.Charm, giver.Ability.RiderAmount);
        }
    }
}
