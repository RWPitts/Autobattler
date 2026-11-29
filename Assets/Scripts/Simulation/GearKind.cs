namespace Autobattler.Simulation
{
    /// <summary>
    /// A normal piece, its stronger Masterwork version, a piece combined from two pieces (two buffs), or an ability piece
    /// (a trigger and an effect, no buffs).
    /// </summary>
    public enum GearKind
    {
        Normal,
        Masterwork,
        Combined,
        Ability
    }
}
