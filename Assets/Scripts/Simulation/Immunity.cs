using System;

namespace Autobattler.Simulation
{
    /// <summary>
    /// The effects a unit can be made immune to: an immune unit ignores new ones and keeps none it had (see
    /// <see cref="Immunities"/>). A set is data, such as a move's <see cref="AbilityDefinition.RiderAmount"/>, so the values
    /// are stored as numbers: never change one.
    /// </summary>
    [Flags]
    public enum Immunity
    {
        None = 0,
        Stun = 1,
        Root = 2,
        Freeze = 4,
        Charm = 8,
        Push = 16
    }
}
