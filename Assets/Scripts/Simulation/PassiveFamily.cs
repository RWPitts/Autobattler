namespace Autobattler.Simulation
{
    /// <summary>
    /// Which passives share a rule. A promotion branch keeps its base passive's rule unless its line replaces it, so each
    /// base rule asks "is this passive one of these?" here instead of naming one passive.
    /// </summary>
    public static class PassiveFamily
    {
        /// <summary>Double damage on a target attacking some other unit.</summary>
        public static bool Backstabs(UnitPassive passive)
        {
            return passive is UnitPassive.Backstab or UnitPassive.GuttingStrike or UnitPassive.FesteringWound or UnitPassive.ShadowFlank or UnitPassive.AmbushStrike
                or UnitPassive.ManaCut or UnitPassive.EdgeAmbush;
        }

        /// <summary>A backstab halves the target's healing for a while.</summary>
        public static bool CutsHealing(UnitPassive passive)
        {
            return passive is UnitPassive.GuttingStrike or UnitPassive.FesteringWound or UnitPassive.ManaCut;
        }

        /// <summary>Charges at the start of the fight.</summary>
        public static bool Charges(UnitPassive passive)
        {
            return passive is UnitPassive.Flank or UnitPassive.RaidTheCamp or UnitPassive.Sack or UnitPassive.Spearhead or UnitPassive.Trample
                or UnitPassive.ShadowFlank or UnitPassive.AmbushStrike or UnitPassive.SilentRaid or UnitPassive.BattleCharge or UnitPassive.EdgeAmbush;
        }

        /// <summary>Charges down its own lane instead of the nearest edge lane.</summary>
        public static bool ChargesOwnLane(UnitPassive passive)
        {
            return passive is UnitPassive.Spearhead or UnitPassive.Trample or UnitPassive.BattleCharge;
        }

        /// <summary>Goes for the enemy healer, else the back line, once its charge ends.</summary>
        public static bool RaidsCamp(UnitPassive passive)
        {
            return passive is UnitPassive.RaidTheCamp or UnitPassive.Sack or UnitPassive.SilentRaid;
        }

        /// <summary>Rages below half HP.</summary>
        public static bool Rages(UnitPassive passive)
        {
            return passive is UnitPassive.Rage or UnitPassive.BloodFrenzy or UnitPassive.UndyingRage or UnitPassive.WarCry or UnitPassive.BloodBond
                or UnitPassive.RecklessLeap or UnitPassive.BattleTrance;
        }

        /// <summary>While raging, its attacks ignore half the target's armor.</summary>
        public static bool PiercesArmorWhileRaging(UnitPassive passive)
        {
            return passive is UnitPassive.BloodFrenzy or UnitPassive.UndyingRage or UnitPassive.RecklessLeap;
        }

        /// <summary>When its own rage starts, every ally next to it rages too.</summary>
        public static bool CallsWarCry(UnitPassive passive)
        {
            return passive is UnitPassive.WarCry or UnitPassive.BloodBond or UnitPassive.BattleTrance;
        }

        /// <summary>Hits back at attackers.</summary>
        public static bool HasThorns(UnitPassive passive)
        {
            return passive is UnitPassive.Thorns or UnitPassive.BrambleHide or UnitPassive.Entwine or UnitPassive.Thicket or UnitPassive.BriarWall
                or UnitPassive.PoisonBarbs or UnitPassive.SnaringThicket;
        }

        /// <summary>Its Thorns hit every attacker, ranged attacks and moves included, not only melee basic attacks.</summary>
        public static bool ThornsHitEveryAttacker(UnitPassive passive)
        {
            return passive is UnitPassive.BrambleHide or UnitPassive.Entwine or UnitPassive.PoisonBarbs;
        }

        /// <summary>Allies next to it have its Thorns too.</summary>
        public static bool SharesThorns(UnitPassive passive)
        {
            return passive is UnitPassive.Thicket or UnitPassive.BriarWall or UnitPassive.SnaringThicket;
        }

        /// <summary>Steals gold with its killing blows.</summary>
        public static bool Pickpockets(UnitPassive passive)
        {
            return passive is UnitPassive.Pickpocket or UnitPassive.Snatch or UnitPassive.LightFingers or UnitPassive.GangUp or UnitPassive.DenOfThieves
                or UnitPassive.Distract or UnitPassive.CutAndRun;
        }

        /// <summary>Its first hit each fight empties the target's mana.</summary>
        public static bool Snatches(UnitPassive passive)
        {
            return passive is UnitPassive.Snatch or UnitPassive.LightFingers or UnitPassive.Distract;
        }

        /// <summary>Steals gold when an ally next to it lands a killing blow.</summary>
        public static bool GangsUp(UnitPassive passive)
        {
            return passive is UnitPassive.GangUp or UnitPassive.DenOfThieves or UnitPassive.CutAndRun;
        }

        /// <summary>Freezes the enemies that come next to it.</summary>
        public static bool Bursts(UnitPassive passive)
        {
            return passive is UnitPassive.RimBurst or UnitPassive.Permafrost or UnitPassive.Shatter or UnitPassive.GlacialWall or UnitPassive.Hoarfrost
                or UnitPassive.IceArmor or UnitPassive.ColdSnap;
        }

        /// <summary>Its burst fires for each new enemy next to it, not once a fight.</summary>
        public static bool BurstsForEachEnemy(UnitPassive passive)
        {
            return passive is UnitPassive.Permafrost or UnitPassive.Shatter or UnitPassive.IceArmor;
        }

        /// <summary>Its burst also freezes every enemy next to any ally in its row.</summary>
        public static bool BurstsAlongRow(UnitPassive passive)
        {
            return passive is UnitPassive.GlacialWall or UnitPassive.Hoarfrost or UnitPassive.ColdSnap;
        }

        /// <summary>Holds a once-a-fight Death Ward.</summary>
        public static bool Wards(UnitPassive passive)
        {
            return passive is UnitPassive.DeathWard or UnitPassive.GuardianSpirit or UnitPassive.Sanctify or UnitPassive.MartyrsGrace or UnitPassive.RetributionWard
                or UnitPassive.SpiritRebuke or UnitPassive.LastRites;
        }

        /// <summary>Its Death Ward is kept for an ally in its team's back row.</summary>
        public static bool WardsBackRow(UnitPassive passive)
        {
            return passive is UnitPassive.GuardianSpirit or UnitPassive.Sanctify or UnitPassive.SpiritRebuke;
        }

        /// <summary>Every ally next to it is also warded once.</summary>
        public static bool WardsNeighbours(UnitPassive passive)
        {
            return passive is UnitPassive.MartyrsGrace or UnitPassive.RetributionWard or UnitPassive.LastRites;
        }

        /// <summary>Picks its target by HP and deals double damage to a target below 30% HP.</summary>
        public static bool HasDeadeye(UnitPassive passive)
        {
            return passive is UnitPassive.Deadeye or UnitPassive.Overwatch or UnitPassive.Suppress or UnitPassive.Spotter or UnitPassive.PiercingShot
                or UnitPassive.KnockbackShot or UnitPassive.Execute;
        }

        /// <summary>Shoots enemies in its team's back row first.</summary>
        public static bool WatchesBackRow(UnitPassive passive)
        {
            return passive is UnitPassive.Overwatch or UnitPassive.Suppress or UnitPassive.KnockbackShot;
        }

        /// <summary>Shoots the enemies in its own lane first, at any range.</summary>
        public static bool SpotsOwnLane(UnitPassive passive)
        {
            return passive is UnitPassive.Spotter or UnitPassive.PiercingShot or UnitPassive.Execute;
        }
    }
}
