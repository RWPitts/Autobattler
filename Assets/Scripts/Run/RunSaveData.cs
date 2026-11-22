using System;

namespace Autobattler.Run
{
    /// <summary>
    /// A whole run as plain data: the game layer serializes it (Unity's JSON tools read these public fields) and gives
    /// it back to <see cref="RunState.Load"/>. It holds the seed, the map, where the player is, lives, stats, the
    /// pending offers, the full <see cref="PrepSaveData"/> and the state of every random generator, so a loaded run
    /// continues exactly like the run it was saved from.
    /// </summary>
    [Serializable]
    public sealed class RunSaveData
    {
        /// <summary>The save format (<see cref="RunRules.SAVE_VERSION"/>); a save of another version is refused.</summary>
        public int version;

        public int seed;
        public MapSaveData map;
        public PrepSaveData prep;
        public int rewardRandomState;

        /// <summary>The floor of the stop the player is on, or 0 before the first move.</summary>
        public int positionFloor;

        public int positionIndex;
        public RunPhase phase;
        public RunStatus status;
        public int lives;
        public int floorReached;
        public int fightsWon;
        public int fightsLost;
        public int fightsDrawn;

        /// <summary>The units on offer at an elite reward or the merchant (empty otherwise).</summary>
        public OfferSaveData[] offers;
    }

    /// <summary>One unit on offer as plain data; an empty <see cref="unitId"/> is a slot already taken.</summary>
    [Serializable]
    public sealed class OfferSaveData
    {
        public string unitId;
        public int starLevel;
        public int price;
    }
}
