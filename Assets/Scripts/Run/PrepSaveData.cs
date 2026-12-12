using System;

namespace Autobattler.Run
{
    /// <summary>
    /// The whole prep state as plain data for a save file: gold, the run's classes, the Recruit
    /// dice and the spare faces, every unit owned and where it stands, the Armory, the gear shop and the random generator. The
    /// fields are public because the game layer serializes them with Unity's JSON tools, which read fields.
    /// </summary>
    [Serializable]
    public sealed class PrepSaveData
    {
        public int gold;
        public int randomState;

        /// <summary>The 6 rotation classes, as <see cref="UnitClass"/> numbers.</summary>
        public int[] classes;

        public UnitSaveData[] units;

        /// <summary>The class of each of the 18 tray faces as a <see cref="UnitClass"/> number, die by die (0 for a face of a kind without a class).</summary>
        public int[] diceFaces;

        /// <summary>The <see cref="FaceKind"/> of each of the 18 tray faces as a number, die by die.</summary>
        public int[] diceFaceKinds;

        /// <summary>The class of each spare face as a <see cref="UnitClass"/> number, in order (0 for a face of a kind without a class).</summary>
        public int[] spareFaces;

        /// <summary>The <see cref="FaceKind"/> of each spare face as a number, in order.</summary>
        public int[] spareFaceKinds;

        /// <summary>The catalog id each of the 3 dice shows in the current throw, or an empty string for none.</summary>
        public string[] throwCards;

        /// <summary>The face (0 to 5 on its die) each of the 3 dice landed on in the current throw.</summary>
        public int[] throwFaces;

        /// <summary>The class each of the 3 dice's units shows in the current throw as a <see cref="UnitClass"/> number (a Wild's taken class).</summary>
        public int[] throwClasses;

        /// <summary>The Steady Hand bonus levels each of the 3 dice landed with (0 to <see cref="RunRules.STEADY_HAND_MAX_BONUS_LEVELS"/>); a save taken after a Rethrow can carry them.</summary>
        public int[] throwSteadyLevels;

        /// <summary>The rolls left this prep.</summary>
        public int rollsLeft;

        /// <summary>The ids of the normal pieces of an open Gear pick, or empty when none is open.</summary>
        public string[] gearPickIds;

        /// <summary>The id of every piece in the Armory, in order.</summary>
        public string[] armoryIds;

        /// <summary>For each piece of <see cref="armoryIds"/>, whether it is the Masterwork version.</summary>
        public bool[] armoryMasterwork;

        /// <summary>For each piece of <see cref="armoryIds"/>, the second id of a combined piece, or an empty string for any other piece.</summary>
        public string[] armorySecondIds;

        /// <summary>The id of the normal piece on each gear shop card, or an empty string for a card already bought.</summary>
        public string[] shopIds;

        /// <summary>For each card of <see cref="shopIds"/>, whether it is the piece's Masterwork version (Masterwork Stock).</summary>
        public bool[] shopMasterwork;

        /// <summary>Whether the gear shop's cards stay through the next refresh.</summary>
        public bool shopFrozen;

        /// <summary>Whether this prep's free branch switch (Retrain) is used up.</summary>
        public bool retrainUsed;

        /// <summary>The Rethrows this prep has had, free or paid (the next one's price climbs with them).</summary>
        public int rethrowsThisPrep;
    }

    /// <summary>One unit the player owns, as plain data: what it is, its rank, its XP toward the next rank, its slot, its gear slots and the gear it wears.</summary>
    [Serializable]
    public sealed class UnitSaveData
    {
        public string unitId;
        public int rank;
        public int xp;

        /// <summary>The rank the unit joined the party at (training hands over only the XP earned since).</summary>
        public int joinRank;

        /// <summary>The bonus levels of the claim the unit came from (<see cref="OwnedUnit.BonusLevels"/>); a copy's training XP rises with them.</summary>
        public int bonusLevels;

        /// <summary>True for a bench slot (<see cref="benchIndex"/>), false for a board cell (<see cref="column"/>, <see cref="row"/>).</summary>
        public bool onBench;

        public int benchIndex;
        public int column;
        public int row;

        /// <summary>The unit's promotion branch (<see cref="PickOption"/>) as a number: 0 none, 1 first, 2 second.</summary>
        public int branch;

        /// <summary>The upgrade of its branch (<see cref="PickOption"/>) as a number: 0 none, 1 first (the mastery), 2 second.</summary>
        public int upgrade;

        /// <summary>The capstone of its class (<see cref="PickOption"/>) as a number: 0 none, 1 first, 2 second.</summary>
        public int capstone;

        /// <summary>The class whose rule the unit took at Ascension: 0 none, else the <see cref="UnitClass"/> number plus 1.</summary>
        public int ascension;

        /// <summary>How many gear slots the unit has.</summary>
        public int slots;

        /// <summary>The id of every piece the unit wears, in order.</summary>
        public string[] gearIds;

        /// <summary>For each piece of <see cref="gearIds"/>, whether it is the Masterwork version.</summary>
        public bool[] gearMasterwork;

        /// <summary>For each piece of <see cref="gearIds"/>, the second id of a combined piece, or an empty string for any other piece.</summary>
        public string[] gearSecondIds;
    }
}
