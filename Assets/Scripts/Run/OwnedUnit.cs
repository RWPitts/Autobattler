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

        /// <summary>The run's leader and boons, which may change the levels of the promotion picks; null for the base rules.</summary>
        private RunBonuses bonuses;

        /// <param name="picks">The promotion picks it already made (a restored unit), or none.</param>
        /// <param name="joinRank">The rank it joined the party at (a restored unit); its current rank when null.</param>
        /// <param name="bonusLevels">The bonus levels of the claim it came from (<see cref="PrepState.BonusLevelsAt"/>); 0 for an event or Captain unit.</param>
        internal OwnedUnit(CatalogEntry entry, int rank, int xp = 0, UnitPicks picks = default, int? joinRank = null, int bonusLevels = 0)
        {
            Entry = entry;
            Rank = rank;
            Xp = xp;
            Picks = picks;
            JoinRank = joinRank ?? rank;
            BonusLevels = bonusLevels;
            OpenSlotsForRank();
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

        /// <summary>
        /// The bonus levels of the claim the unit came from, kept apart from its rank: when it is used as a copy to train another
        /// unit, each adds +<see cref="RunRules.TRAINING_BONUS_PERCENT_PER_LEVEL"/> percent to the flat training XP. 0 for an event or Captain unit.
        /// </summary>
        public int BonusLevels { get; }

        /// <summary>The XP the unit earned since it joined, which a copy hands over when it trains another unit.</summary>
        public int EarnedXp => TotalXp - UnitXp.ToReachRank(JoinRank);

        /// <summary>The promotion picks the unit made. They stay with the unit through training and falling.</summary>
        public UnitPicks Picks { get; private set; }

        /// <summary>The promotion branch the unit picked, or None.</summary>
        public PickOption Branch => Picks.Branch;

        /// <summary>The upgrade of its branch the unit picked, or None.</summary>
        public PickOption Upgrade => Picks.Upgrade;

        /// <summary>The capstone of its class the unit picked, or None.</summary>
        public PickOption Capstone => Picks.Capstone;

        /// <summary>
        /// Legend: the class's other capstone, on beside <see cref="Capstone"/> from <see cref="RunRules.LEGEND_LEVEL"/> once that
        /// one is picked, when the other has data; None otherwise. It follows from the level and the pick, so it is never saved.
        /// </summary>
        public PickOption LegendCapstone
        {
            get
            {
                if (Rank < RunRules.LEGEND_LEVEL || Capstone == PickOption.None)
                {
                    return PickOption.None;
                }

                PickOption other = Capstone == PickOption.First ? PickOption.Second : PickOption.First;
                return Entry.Options.Has(PromotionPick.Capstone, Branch, other) ? other : PickOption.None;
            }
        }

        /// <summary>The pick the unit may make now (<see cref="UnitPicks.NextPick"/>), or None.</summary>
        public PromotionPick NextPick => Picks.NextPick(Entry.Options, Rank, PickLevel);

        /// <summary>Whether the unit has a promotion pick open now.</summary>
        public bool CanPromote => NextPick != PromotionPick.None;

        /// <summary>The version of its move the unit fights with.</summary>
        public MoveForm Form => new MoveForm(Branch, Upgrade);

        /// <summary>The level at which the unit may make a pick: <see cref="RunRules.PickLevel"/>, unless the run's leader changes it.</summary>
        public int PickLevel(PromotionPick pick)
        {
            return bonuses?.PickLevel(pick) ?? RunRules.PickLevel(pick);
        }

        /// <summary>
        /// How many pieces of gear the unit can wear: at least what its level opens (<see cref="RunRules.SlotsAtLevel"/>), more after a
        /// camp's Forge, up to <see cref="RunRules.MAX_SLOTS"/>.
        /// </summary>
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

        /// <summary>Keeps the higher of its own slot count and <paramref name="slots"/> (a restored unit, training, its level).</summary>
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

        /// <summary>Makes one pick. The caller checks the rules first (<see cref="NextPick"/> and the option's data).</summary>
        internal void Pick(PromotionPick pick, PickOption option)
        {
            Picks = Picks.With(pick, option);
        }

        /// <summary>Takes all its picks at once (training passing a copy's picks on). The caller checks the rules first.</summary>
        internal void TakePicks(UnitPicks picks)
        {
            Picks = picks;
        }

        /// <summary>Retrain: switches a promoted unit to its other branch and clears the upgrade, so it picks that again; its later picks stay.</summary>
        internal void SwitchBranch()
        {
            PickOption other = Branch == PickOption.First ? PickOption.Second : PickOption.First;
            Picks = new UnitPicks(other, PickOption.None, Capstone, Picks.Ascended);
        }

        /// <summary>Takes another class's rule at Ascension. The caller checks the rules first.</summary>
        internal void Ascend(UnitClass unitClass)
        {
            Picks = Picks.WithAscension(unitClass);
        }

        /// <summary>Gives XP, ranking the unit up as often as it earns; returns how many ranks it gained.</summary>
        internal int AddXp(int amount)
        {
            int before = Rank;
            (Rank, Xp) = UnitXp.Advance(Rank, Xp, amount);
            OpenSlotsForRank();
            return Rank - before;
        }

        private void OpenSlotsForRank()
        {
            KeepMoreSlots(RunRules.SlotsAtLevel(Rank));
        }
    }
}
