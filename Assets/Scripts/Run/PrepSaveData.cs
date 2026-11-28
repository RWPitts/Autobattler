using System;

namespace Autobattler.Run
{
    /// <summary>
    /// The whole prep state as plain data for a save file: gold, party level and XP, the run's classes and mode, the
    /// shop's cards and freeze or the Recruit dice, every unit owned and where it stands, and the random generator. The
    /// fields are public because the game layer serializes them with Unity's JSON tools, which read fields.
    /// </summary>
    [Serializable]
    public sealed class PrepSaveData
    {
        public int gold;
        public int randomState;
        public int partyLevel;
        public int partyXp;

        /// <summary>The 6 rotation classes, as <see cref="UnitClass"/> numbers.</summary>
        public int[] classes;

        /// <summary>The catalog id on each of the 3 shop cards, or an empty string for a card already bought.</summary>
        public string[] shopCards;

        public bool shopFrozen;
        public UnitSaveData[] units;

        /// <summary>The run's <see cref="RunMode"/> as a number. A save from before the modes has 0, which is Shop.</summary>
        public int mode;

        /// <summary>Dice runs only: the class of each of the 18 tray faces as a <see cref="UnitClass"/> number, die by die.</summary>
        public int[] diceFaces;

        /// <summary>Dice runs only: the catalog id each of the 3 dice shows in the current throw, or an empty string for none.</summary>
        public string[] throwCards;

        /// <summary>Dice runs only: the face (0 to 5 on its die) each of the 3 dice landed on in the current throw.</summary>
        public int[] throwFaces;

        /// <summary>Dice runs only: the rolls left this prep.</summary>
        public int rollsLeft;
    }

    /// <summary>One unit the player owns, as plain data: what it is, its rank, its XP toward the next rank and its slot.</summary>
    [Serializable]
    public sealed class UnitSaveData
    {
        public string unitId;
        public int rank;
        public int xp;
        public bool wounded;
        public int sellPriceLimit;

        /// <summary>Whether <see cref="sellPriceLimit"/> is a limit (a claimed unit's is 0). Saves from before it have none: a limit above 0 counts as one.</summary>
        public bool hasSellPriceLimit;

        /// <summary>True for a bench slot (<see cref="benchIndex"/>), false for a board cell (<see cref="column"/>, <see cref="row"/>).</summary>
        public bool onBench;

        public int benchIndex;
        public int column;
        public int row;

        /// <summary>The unit's <see cref="PromotionBranch"/> as a number: 0 none, 1 first, 2 second. Saves from before promotions have 0.</summary>
        public int branch;
    }
}
