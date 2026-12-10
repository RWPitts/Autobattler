namespace Autobattler.Simulation
{
    /// <summary>
    /// The level-20 capstone a unit fights with: one of its class's 2, or None. Capstone assets store the numbers, so the list
    /// is append-only: never change or reuse a value.
    /// </summary>
    public enum ClassCapstone
    {
        None = 0,
        LastStand = 1,
        Challenge = 2,
        HallowedGround = 3,
        Martyrdom = 4,
        WildGrowth = 5,
        Regrowth = 6,
        TwinCast = 7,
        Blink = 8,
        EagleEye = 9,
        Snares = 10,
        Dominate = 11,
        CurseLink = 12,
        Bloodlust = 13,
        Rampage = 14,
        ShadowStep = 15,
        AssassinsEdge = 16
    }
}
