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

        /// <summary>The special face cards on offer at an elite reward or the merchant (empty otherwise).</summary>
        public FaceOfferSaveData[] faceOffers;

        /// <summary>Whether a face card is being placed: the face offer (elite reward, merchant) or event choice at <see cref="facePlacementIndex"/>.</summary>
        public bool facePlacementOpen;

        public int facePlacementIndex;

        /// <summary>The Gilded faces Gilded Path still has to place on the map (0 when none). Older saves lack it and read 0.</summary>
        public int gildedPathLeft;
        /// <summary>The units waiting on the Fallen step (empty otherwise), each with the choice made so far.</summary>
        public FallenSaveData[] fallen;

        /// <summary>Whether the run has picked its <see cref="leader"/>.</summary>
        public bool hasLeader;

        public LeaderKind leader;

        /// <summary>The leaders on offer at the leader pick before one is chosen (empty otherwise).</summary>
        public LeaderKind[] leaderOffers;

        /// <summary>
        /// The catalog ids of the Captain's units while the leader pick waits for one (empty otherwise). A Banner-Bearer's
        /// pending carve needs nothing more: it is the leader pick phase with that leader.
        /// </summary>
        public string[] captainOffers;

        /// <summary>The boons taken, in pick order; their count is the boon picks done.</summary>
        public BoonKind[] boons;

        /// <summary>The open boon pick's cards (empty outside a boon pick), so a reload shows the same cards.</summary>
        public BoonKind[] boonOffers;

        /// <summary>Whether the open boon pick's free reroll is used.</summary>
        public bool boonRerollUsed;

        /// <summary>Whether an elite has been won: the first elite win makes the second boon pick due.</summary>
        public bool eliteWon;

        /// <summary>The choices already made at the camp the player is on (Long Rest gives two; empty otherwise).</summary>
        public CampChoice[] campChoices;
    }

    /// <summary>One unit that fell, as plain data: the unit with the board slot it fell from, and the choice made so far (a <see cref="FallenChoice"/> number).</summary>
    [Serializable]
    public sealed class FallenSaveData
    {
        public UnitSaveData unit;
        public int choice;
    }

    /// <summary>One special face card on offer as plain data: its <see cref="FaceKind"/> and price, or a card already taken.</summary>
    [Serializable]
    public sealed class FaceOfferSaveData
    {
        public bool taken;
        public FaceKind kind;
        public int price;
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
