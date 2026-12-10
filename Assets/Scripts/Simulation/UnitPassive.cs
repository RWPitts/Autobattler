namespace Autobattler.Simulation
{
    /// <summary>A rule a unit carries all fight long, with no mana and no cast.</summary>
    public enum UnitPassive
    {
        None,

        /// <summary>Its basic attacks deal double damage when the target is attacking some other unit.</summary>
        Backstab,

        /// <summary>While alive, takes half of every hit aimed at the nearest ally behind it in its lane.</summary>
        Guard,

        /// <summary>Once a fight, the first ally on its team (itself included) that would fall survives at 1 HP and is healed.</summary>
        DeathWard,

        /// <summary>A melee attacker takes damage every time its basic attack hits this unit.</summary>
        Thorns,

        /// <summary>Below half HP, attacks twice as fast and heals for a quarter of its basic-attack damage.</summary>
        Rage,

        /// <summary>Each basic attack goes to the enemy with the fewest HP in range, and deals double damage to a target below 30% of its max HP.</summary>
        Deadeye,

        /// <summary>Once a fight, the first tick an enemy is next to it, every enemy next to it is frozen.</summary>
        RimBurst,

        /// <summary>At the start of the fight, charges down the nearest edge lane, then fights as normal.</summary>
        Flank,

        /// <summary>Every killing blow it lands (a basic attack or a cast) steals gold; only a player's Cutpurse pays out.</summary>
        Pickpocket,

        /// <summary>While alive, takes half of every hit aimed at any ally in its back row, wherever it stands.</summary>
        Sentinel,

        /// <summary>Sentinel, and an enemy whose hit it guarded takes the guarded share back as magic damage.</summary>
        Warden,

        /// <summary>While alive, takes half of every hit aimed at any ally behind it in its lane.</summary>
        Bulwark,

        /// <summary>Bulwark, and also guards the 2 cells diagonally behind it.</summary>
        Rampart,

        /// <summary>Backstab, and a backstab halves the target's healing for a while.</summary>
        GuttingStrike,

        /// <summary>Gutting Strike, and the healing cut also reaches every enemy next to the target.</summary>
        FesteringWound,

        /// <summary>Backstab, and at the start of the fight it charges down the nearest edge lane like a Flank.</summary>
        ShadowFlank,

        /// <summary>Shadow Flank, and its first backstab each fight also stuns the target.</summary>
        AmbushStrike,

        /// <summary>Rage, and while raging its attacks ignore half the target's armor.</summary>
        BloodFrenzy,

        /// <summary>Blood Frenzy, and once a fight a blow that would kill it while raging leaves it at 1 HP.</summary>
        UndyingRage,

        /// <summary>Rage, and when its own rage starts every ally next to it rages too, for as long as it does.</summary>
        WarCry,

        /// <summary>War Cry, and it also rages for a while when an ally next to it falls.</summary>
        BloodBond,

        /// <summary>Thorns that hit every attacker: ranged attacks and moves included.</summary>
        BrambleHide,

        /// <summary>Bramble Hide, and the first enemy that hits it each fight is rooted.</summary>
        Entwine,

        /// <summary>Thorns, and every ally next to it has its Thorns too.</summary>
        Thicket,

        /// <summary>Thicket, and so does every ally in its row.</summary>
        BriarWall,

        /// <summary>Pickpocket, and its first hit each fight empties the target's mana.</summary>
        Snatch,

        /// <summary>Snatch, and every 3rd hit empties the target's mana too.</summary>
        LightFingers,

        /// <summary>Pickpocket, and it also steals gold when an ally next to it lands a killing blow.</summary>
        GangUp,

        /// <summary>Gang Up, and allies in its row count too.</summary>
        DenOfThieves,

        /// <summary>Rime Burst that fires for each new enemy that comes next to it, not once a fight.</summary>
        Permafrost,

        /// <summary>Permafrost, and an enemy it froze takes double damage from the next hit it takes while frozen.</summary>
        Shatter,

        /// <summary>Rime Burst that freezes every enemy next to it or to any ally in its row.</summary>
        GlacialWall,

        /// <summary>Glacial Wall, and the enemies it froze stay rooted for a while after the freeze ends.</summary>
        Hoarfrost,

        /// <summary>Death Ward kept for the first ally in its team's back row that would fall.</summary>
        GuardianSpirit,

        /// <summary>Guardian Spirit, and the saved ally is also shielded for the ward's amount.</summary>
        Sanctify,

        /// <summary>Death Ward, and every ally next to it is also warded once a fight.</summary>
        MartyrsGrace,

        /// <summary>Martyr's Grace, and when one of its wards saves an ally, every enemy next to that ally is stunned.</summary>
        RetributionWard,

        /// <summary>Flank, and after the charge it goes for the enemy healer, else the back line.</summary>
        RaidTheCamp,

        /// <summary>Raid the Camp, and the unit it goes for is stunned when it first reaches it.</summary>
        Sack,

        /// <summary>Flank that charges down its own lane instead of the nearest edge lane.</summary>
        Spearhead,

        /// <summary>Spearhead, and every enemy it passes on the charge is stunned.</summary>
        Trample,

        /// <summary>Deadeye that shoots enemies in its team's back row first, then the lowest-HP enemy in range.</summary>
        Overwatch,

        /// <summary>Overwatch, and its hits on an enemy in its team's back row also root it.</summary>
        Suppress,

        /// <summary>Deadeye that shoots the lowest-HP enemy in its own lane at any range, else the lowest-HP enemy in range.</summary>
        Spotter,

        /// <summary>Spotter, and each shot also hits the enemy behind its target in that lane.</summary>
        PiercingShot,

        /// <summary>A treant's: the first enemy that comes next to it is rooted for a while (Snaring Saplings).</summary>
        SnaringRoots,

        /// <summary>Guard, and when it falls every ally in its lane heals a share of its own max HP (Heartwood's oak).</summary>
        Heartwood,

        /// <summary>Sentinel, and when an enemy reaches its team's back row it steps into an empty cell next to that enemy, every 4 s at most.</summary>
        Intercept,

        /// <summary>Bulwark, and it can't be stunned, rooted, frozen or pushed while a living ally stands behind it in its lane.</summary>
        StandFast,

        /// <summary>Guardian Spirit, and the enemy whose blow its ward stopped is charmed and pushed 1 cell back.</summary>
        SpiritRebuke,

        /// <summary>Martyr's Grace, and an ally one of its wards saves has its mana filled.</summary>
        LastRites,

        /// <summary>Bramble Hide, and its Thorns also wither the attacker (half healing) for a while.</summary>
        PoisonBarbs,

        /// <summary>Thicket, and an enemy that sets off its Thorns 3 times is rooted for a while; its count then starts again.</summary>
        SnaringThicket,

        /// <summary>Permafrost, and each burst also shields it for a share of its max HP.</summary>
        IceArmor,

        /// <summary>Glacial Wall, and the burst fires again each time an ally in its row falls.</summary>
        ColdSnap,

        /// <summary>Overwatch, and its hits on an enemy in its team's back row push it 1 cell back.</summary>
        KnockbackShot,

        /// <summary>Spotter, and its shot on an enemy in its lane below 15% HP deals that enemy's HP and shield, so it falls unless saved.</summary>
        Execute,

        /// <summary>Blood Frenzy, and when its rage starts it leaps into an empty cell next to the lowest-HP enemy.</summary>
        RecklessLeap,

        /// <summary>War Cry, and while raging it and every ally its War Cry set raging can't be stunned or rooted.</summary>
        BattleTrance,

        /// <summary>Raid the Camp, and it is in Stealth during its charge and for a while after.</summary>
        SilentRaid,

        /// <summary>Spearhead, and when it charges every ally in its lane is Hasted for a while.</summary>
        BattleCharge,

        /// <summary>Snatch, and its first hit each fight also charms the target for a while.</summary>
        Distract,

        /// <summary>Gang Up, and after each steal it is in Stealth for a while.</summary>
        CutAndRun,

        /// <summary>Gutting Strike, and a backstab also empties the target's mana.</summary>
        ManaCut,

        /// <summary>Shadow Flank, and when it charges every enemy in the edge lane it charges down is chilled for a while.</summary>
        EdgeAmbush
    }
}
