namespace Autobattler.Run
{
    /// <summary>
    /// The leader the player picks at the start of a run: a passive that bends the run's strategy. Its numbers are in
    /// <see cref="RunRules"/> and <see cref="RunBonuses"/> answers what it changes.
    /// </summary>
    public enum LeaderKind
    {
        /// <summary>Each promotion pick comes 2 levels early (<see cref="RunRules.DrillmasterPickLevel"/>).</summary>
        Drillmaster,

        /// <summary>The run starts with a unit at level 3, picked from one offered for each of the run's classes.</summary>
        Captain,

        /// <summary>The run starts with <see cref="RunRules.BANNER_FACES"/> spare Class faces of a class the player picks.</summary>
        BannerBearer,

        /// <summary>A pair's claim carries <see cref="RunRules.TWINBINDER_PAIR_BONUS_LEVELS"/> bonus levels (levels or training XP) instead of one; a triple's are as usual.</summary>
        Twinbinder,

        /// <summary>The gear shop shows <see cref="RunRules.QUARTERMASTER_GEAR_SHOP_SIZE"/> pieces, and normal and combined pieces sell for their full price.</summary>
        Quartermaster,

        /// <summary>After each won fight, 1 gold for every <see cref="RunRules.TREASURER_GOLD_STEP"/> gold held, up to <see cref="RunRules.TREASURER_MAX_GOLD"/>.</summary>
        Treasurer,
    }
}
