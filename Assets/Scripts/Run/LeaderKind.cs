namespace Autobattler.Run
{
    /// <summary>
    /// The leader the player picks at the start of a run: a passive that bends the run's strategy. Its numbers are in
    /// <see cref="RunRules"/> and <see cref="RunBonuses"/> answers what it changes.
    /// </summary>
    public enum LeaderKind
    {
        /// <summary>Units promote at <see cref="RunRules.DRILLMASTER_PROMOTION_RANK"/> and master at <see cref="RunRules.DRILLMASTER_MASTERY_RANK"/>.</summary>
        Drillmaster,

        /// <summary>The run starts with a tier 2 unit at rank 3, picked from 3 offered in the run's classes.</summary>
        Captain,

        /// <summary>The run starts with a free carve of one face on each die into a class the player picks.</summary>
        BannerBearer,

        /// <summary>A pair's claim is <see cref="RunRules.TWINBINDER_PAIR_RANK_BONUS"/> ranks above the recruit rank.</summary>
        Twinbinder,

        /// <summary>The gear shop shows <see cref="RunRules.QUARTERMASTER_GEAR_SHOP_SIZE"/> pieces, and normal and combined pieces sell for their full price.</summary>
        Quartermaster,

        /// <summary>After each won fight, 1 gold for every <see cref="RunRules.TREASURER_GOLD_STEP"/> gold held, up to <see cref="RunRules.TREASURER_MAX_GOLD"/>.</summary>
        Treasurer,
    }
}
