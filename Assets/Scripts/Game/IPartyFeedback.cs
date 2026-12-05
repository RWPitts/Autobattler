using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// The juice of the party actions that work on both the prep screen and the map: releasing a unit, putting gear on,
    /// moving it and taking it off, and a refusal. <see cref="PrepCommands"/> calls it once the rules have answered.
    /// Prep's is <see cref="PrepFeedback"/>; the map has its own.
    /// </summary>
    public interface IPartyFeedback
    {
        /// <summary>A unit was released from <paramref name="slot"/>.</summary>
        void Released(Slot slot, OwnedUnit unit);

        /// <summary>An action was refused for <paramref name="result"/>.</summary>
        void Failed(PrepResult result);

        /// <summary>A piece went onto the unit in <paramref name="unit"/>, dropped at <paramref name="from"/> on the panel.</summary>
        void Equipped(Vector2 from, Slot unit, OwnedGear piece);

        /// <summary>A worn piece was taken off into the Armory, dropped at <paramref name="from"/> on the panel.</summary>
        void Unequipped(Vector2 from, OwnedGear piece);
    }
}
