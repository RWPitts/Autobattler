namespace Autobattler.Simulation
{
    /// <summary>
    /// A stunned or frozen unit can't move, attack or cast. A rooted unit can't move. A hexed unit has half its armor
    /// and magic resist. Freeze is its own kind so playback can show ice instead of stars.
    /// </summary>
    public enum StatusKind
    {
        Stun,
        Root,
        Freeze,
        Hex
    }
}
