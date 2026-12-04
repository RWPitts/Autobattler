using System;

namespace Autobattler.Run
{
    /// <summary>
    /// A whole run as plain data: the game layer serializes it (Unity's JSON tools read these public fields) and gives
    /// it back to <see cref="RunState.Load"/>. It holds the seed, the map, where the player is, hearts, stats, the
    /// pending offers, the full <see cref="PrepSaveData"/> and the state of every random generator, so a loaded run
    /// continues exactly like the run it was saved from.
    /// </summary>
    [Serializable]
    public sealed class RunSaveData
    {
        /// <summary>The save format (<see cref="RunRules.SAVE_VERSION"/>); a save of any other version is refused.</summary>
        public int version;

        public int seed;
        public MapSaveData map;
        public PrepSaveData prep;
        public int rewardRandomState;

        /// <summary>The floor of the stop the player is on, or 0 before the first move.</summary>
        public int positionFloor;

        public int positionIndex;

        /// <summary>The floors of the stops walked, in order, the current one last (empty before the first move).</summary>
        public int[] pathFloors;

        /// <summary>The stop indices of the stops walked, matching <see cref="pathFloors"/>.</summary>
        public int[] pathIndices;

        public RunPhase phase;
        public RunStatus status;
        public int hearts;
        public int floorReached;
        public int fightsWon;
        public int fightsLost;

        /// <summary>On the Fallen step: whether the fight was won, so confirming goes on like a win (else it is a retry of the stop). Older saves lack it: their Fallen steps all followed a loss.</summary>
        public bool fallenAfterWin;

        /// <summary>The gear on offer at an elite reward or the merchant (empty otherwise).</summary>
        public OfferSaveData[] offers;
        /// <summary>The units waiting on the Fallen step (empty otherwise), each with the choice made so far.</summary>
        public FallenSaveData[] fallen;
    }

    /// <summary>One unit that fell, as plain data: the unit with the board slot it fell from, and the choice made so far (a <see cref="FallenChoice"/> number).</summary>
    [Serializable]
    public sealed class FallenSaveData
    {
        public UnitSaveData unit;
        public int choice;
    }

    /// <summary>One piece of gear on offer as plain data; an empty <see cref="gearId"/> is a slot already taken.</summary>
    [Serializable]
    public sealed class OfferSaveData
    {
        public string gearId;
        public bool masterwork;
        public int price;
    }
}
