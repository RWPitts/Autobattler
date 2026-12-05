namespace Autobattler.Simulation
{
    /// <summary>
    /// A unit's origin, the second trait beside its class (see <see cref="TraitCounts"/>). Monsters and summons have none.
    /// Unit assets store the number: add new values at the end only.
    /// </summary>
    public enum UnitOrigin
    {
        None = 0,
        Radiant = 1,
        Frostborn = 2,
        Emberborn = 3,
        Stormborn = 4,
        Feyborn = 5,
        Hollow = 6
    }
}
