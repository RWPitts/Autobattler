namespace Autobattler.Simulation
{
    /// <summary>A rule a unit carries all fight long, with no mana and no cast.</summary>
    public enum UnitPassive
    {
        None,

        /// <summary>Its basic attacks deal double damage when the target is attacking some other unit.</summary>
        Backstab
    }
}
