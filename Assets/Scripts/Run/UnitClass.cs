namespace Autobattler.Run
{
    /// <summary>
    /// The eight classes of the Recruit dice (each run draws six of them, see <see cref="ClassRotation"/>), then Monster: the class of
    /// enemy-only units, which is not part of <see cref="RunRules.CLASS_COUNT"/> and is never sold.
    /// </summary>
    public enum UnitClass
    {
        Paladin = 0,
        Rogue = 1,
        Druid = 2,
        Wizard = 3,
        Cleric = 4,
        Ranger = 5,
        Warlock = 6,
        Barbarian = 7,
        Monster = 8,
    }
}
