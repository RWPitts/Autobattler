using System;
using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>
    /// A unit the player owns (on the bench or the board): one individual with its own rank and XP, gear slots and the
    /// gear it wears. Fighting and training change them; the roster holds the unit in a slot and moves it between slots.
    /// </summary>
    public sealed class OwnedUnit
    {
        private readonly List<OwnedGear> gear = new List<OwnedGear>(RunRules.MAX_SLOTS);

        /// <summary>The run's leader and boons, which may change the promotion and mastery ranks; null for the base rules.</summary>
        private RunBonuses bonuses;

        /// <param name="branch">The promotion branch it already picked (a restored unit), or None.</param>
        /// <param name="joinRank">The rank it joined the party at (a restored unit); its current rank when null.</param>
        internal OwnedUnit(CatalogEntry entry, int rank, int xp = 0, PromotionBranch branch = PromotionBranch.None, int? joinRank = null)
        {
            Entry = entry;
            Rank = rank;
            Xp = xp;
            Branch = branch;
            JoinRank = joinRank ?? rank;
        }

        public CatalogEntry Entry { get; }
        public int Rank { get; private set; }

        /// <summary>The XP toward the next rank (always 0 at the maximum rank).</summary>
        public int Xp { get; private set; }

        /// <summary>The XP this unit needs to reach the next rank; 0 at the maximum rank.</summary>
        public int XpToNext => UnitXp.ToNextRank(Rank);

        /// <summary>All the XP the unit stands for, from rank 1.</summary>
        public int TotalXp => UnitXp.Total(Rank, Xp);

        /// <summary>The rank the unit joined the party at.</summary>
        public int JoinRank { get; }

        /// <summary>The XP the unit earned since it joined, which a copy hands over when it trains another unit.</summary>
        public int EarnedXp => TotalXp - UnitXp.ToReachRank(JoinRank);

        /// <summary>The promotion branch the unit picked, or None. It stays with the unit through training and falling.</summary>
        public PromotionBranch Branch { get; private set; }

        /// <summary>The rank at which the unit may pick a branch: <see cref="RunRules.PROMOTION_RANK"/>, unless the run's leader changes it.</summary>
        public int PromotionRank => bonuses?.PromotionRank ?? RunRules.PROMOTION_RANK;

        /// <summary>The rank at which its branch becomes its mastered move: <see cref="RunRules.MASTERY_RANK"/>, unless the run's leader changes it.</summary>
        public int MasteryRank => bonuses?.MasteryRank ?? RunRules.MASTERY_RANK;

        /// <summary>Whether the unit may pick a branch now: it has reached <see cref="PromotionRank"/> and has none yet.</summary>
        public bool CanPromote => Rank >= PromotionRank && Branch == PromotionBranch.None;

        /// <summary>Whether its branch has become its mastered move: it has a branch and has reached <see cref="MasteryRank"/>.</summary>
        public bool IsMastered => Branch != PromotionBranch.None && Rank >= MasteryRank;

        /// <summary>The version of its move the unit fights with.</summary>
        public MoveForm Form => new MoveForm(Branch, IsMastered);

        /// <summary>How many pieces of gear the unit can wear: <see cref="RunRules.START_SLOTS"/> at first, up to <see cref="RunRules.MAX_SLOTS"/>.</summary>
        public int Slots { get; private set; } = RunRules.START_SLOTS;

        /// <summary>The pieces the unit wears, at most <see cref="Slots"/>.</summary>
        public IReadOnlyList<OwnedGear> Gear => gear;

        public bool HasFreeSlot => gear.Count < Slots;

        /// <summary>Whether a camp's Forge can give the unit another slot.</summary>
        public bool CanTakeSlot => Slots < RunRules.MAX_SLOTS;

        /// <summary>Makes the unit follow the run's leader and boons (the roster calls it for every unit it takes).</summary>
        internal void FollowBonuses(RunBonuses runBonuses)
        {
            bonuses = runBonuses;
        }

        /// <summary>Gives the unit one more gear slot (<see cref="CanTakeSlot"/> must hold).</summary>
        internal void AddSlot()
        {
            if (!CanTakeSlot)
            {
                throw new InvalidOperationException("The unit already has the most gear slots.");
            }

            Slots++;
        }

        /// <summary>Sets the slot count (a restored unit), or keeps the higher of its own and <paramref name="slots"/> (training).</summary>
        internal void KeepMoreSlots(int slots)
        {
            if (slots < RunRules.START_SLOTS || slots > RunRules.MAX_SLOTS)
            {
                throw new ArgumentOutOfRangeException(nameof(slots));
            }

            Slots = Math.Max(Slots, slots);
        }

        /// <summary>Puts a piece on a free slot (<see cref="HasFreeSlot"/> must hold).</summary>
        internal void Wear(OwnedGear piece)
        {
            if (!HasFreeSlot)
            {
                throw new InvalidOperationException("The unit has no free gear slot.");
            }

            gear.Add(piece);
        }

        /// <summary>Takes off the piece at an index of <see cref="Gear"/> and returns it.</summary>
        internal OwnedGear TakeOff(int index)
        {
            OwnedGear piece = gear[index];
            gear.RemoveAt(index);
            return piece;
        }

        /// <summary>Puts another piece in the place of the piece at an index of <see cref="Gear"/>.</summary>
        internal void ReplaceAt(int index, OwnedGear piece)
        {
            gear[index] = piece;
        }

        /// <summary>Takes off every piece the unit wears and returns them.</summary>
        internal List<OwnedGear> TakeOffAll()
        {
            var pieces = new List<OwnedGear>(gear);
            gear.Clear();
            return pieces;
        }

        /// <summary>Sets the unit's branch. The caller checks the rules first (<see cref="CanPromote"/>, or training passing a copy's branch on).</summary>
        internal void Promote(PromotionBranch branch)
        {
            Branch = branch;
        }

        /// <summary>Gives XP, ranking the unit up as often as it earns; returns how many ranks it gained.</summary>
        internal int AddXp(int amount)
        {
            int before = Rank;
            (Rank, Xp) = UnitXp.Advance(Rank, Xp, amount);
            return Rank - before;
        }
    }
}
