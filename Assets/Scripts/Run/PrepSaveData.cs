using System;

namespace Autobattler.Run
{
    /// <summary>
    /// The whole prep state as plain data for a save file: gold, party level and XP, the run's classes, the shop's cards
    /// and freeze, every unit owned and where it stands, and the shop's random generator. The fields are public because
    /// the game layer serializes them with Unity's JSON tools, which read fields.
    /// </summary>
    [Serializable]
    public sealed class PrepSaveData
    {
        public int gold;
        public int randomState;
        public int nextAcquiredOrder;
        public int partyLevel;
        public int partyXp;

        /// <summary>The 6 rotation classes, as <see cref="UnitClass"/> numbers.</summary>
        public int[] classes;

        /// <summary>The catalog id on each of the 3 shop cards, or an empty string for a card already bought.</summary>
        public string[] shopCards;

        public bool shopFrozen;
        public UnitSaveData[] units;
    }

    /// <summary>One unit the player owns, as plain data: what it is, its stars, the gold spent on it, when it was acquired and its slot.</summary>
    [Serializable]
    public sealed class UnitSaveData
    {
        public string unitId;
        public int starLevel;
        public int goldSpent;
        public int acquiredOrder;

        /// <summary>True for a bench slot (<see cref="benchIndex"/>), false for a board cell (<see cref="column"/>, <see cref="row"/>).</summary>
        public bool onBench;

        public int benchIndex;
        public int column;
        public int row;
    }
}
