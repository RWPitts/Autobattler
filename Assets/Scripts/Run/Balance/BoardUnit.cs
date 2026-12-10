using System;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// One unit of a reference board: a catalog unit at a rank, and the training copies recruited for it (each is worth
    /// <see cref="RunRules.TRAIN_XP"/> XP times the Act's XP scale; a fresh copy has earned nothing yet).
    /// </summary>
    public readonly struct BoardUnit
    {
        public BoardUnit(CatalogEntry entry, int rank, int copies = 0)
        {
            if (rank < 1 || rank > SimulationRules.MAX_RANK)
            {
                throw new ArgumentOutOfRangeException(nameof(rank));
            }

            if (copies < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(copies));
            }

            Entry = entry ?? throw new ArgumentNullException(nameof(entry));
            Rank = rank;
            Copies = copies;
        }

        public CatalogEntry Entry { get; }
        public int Rank { get; }

        /// <summary>The training copies recruited for the unit on top of the unit itself.</summary>
        public int Copies { get; }

        /// <summary>What the unit stands for: its tier for the unit and again for every training copy.</summary>
        public int TierPoints => Entry.Tier * (1 + Copies);

        /// <summary>A unit that joined at the Act's starting level, earned some XP in fights and was trained with copies: its rank follows from all of that XP.</summary>
        public static BoardUnit Trained(CatalogEntry entry, int copies, int fightXp)
        {
            int act = RunRules.CURRENT_ACT;
            int xp = fightXp + copies * RunRules.TRAIN_XP * RunRules.ActXpScale(act);
            return new BoardUnit(entry, UnitXp.Advance(RunRules.ActStartingLevel(act), 0, xp).Rank, copies);
        }
    }
}
