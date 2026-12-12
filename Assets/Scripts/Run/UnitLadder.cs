using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>What a level on a unit's ladder brings.</summary>
    public enum LadderKind
    {
        Branch,
        SecondSlot,
        ClassUpgrade,
        Upgrade,
        ThirdSlot,
        Capstone,
        Ascension,
        Legend,
    }

    public enum LadderState
    {
        /// <summary>The level isn't reached, or a pick before it is still missing.</summary>
        Locked,

        /// <summary>The unit has it: the pick is made, or what the level gives is on.</summary>
        Reached,

        /// <summary>The unit may make this pick now (<see cref="OwnedUnit.NextPick"/>).</summary>
        PickOpen,
    }

    public readonly struct LadderNode
    {
        public LadderNode(int level, LadderKind kind, LadderState state)
        {
            Level = level;
            Kind = kind;
            State = state;
        }

        public int Level { get; }
        public LadderKind Kind { get; }
        public LadderState State { get; }
    }

    /// <summary>The 8 milestones of a unit's levels, sorted by level, with the pick levels of the run it is in.</summary>
    public static class UnitLadder
    {
        public static IReadOnlyList<LadderNode> For(OwnedUnit unit)
        {
            return Build(unit.Rank, unit.Picks, unit.NextPick, unit.Slots, unit.PickLevel);
        }

        /// <summary>The ladder of a unit not yet owned, joining at <paramref name="rank"/> with no pick made.</summary>
        public static IReadOnlyList<LadderNode> ForRecruit(CatalogEntry entry, int rank, RunBonuses bonuses)
        {
            PromotionPick open = default(UnitPicks).NextPick(entry.Options, rank, bonuses.PickLevel);
            return Build(rank, default, open, RunRules.SlotsAtLevel(rank), bonuses.PickLevel);
        }

        private static LadderNode[] Build(int rank, UnitPicks picks, PromotionPick open, int slots, Func<PromotionPick, int> levelOf)
        {
            LadderNode Pick(PromotionPick pick, LadderKind kind)
            {
                LadderState state = picks.IsMade(pick) ? LadderState.Reached : pick == open ? LadderState.PickOpen : LadderState.Locked;
                return new LadderNode(levelOf(pick), kind, state);
            }

            LadderNode Gift(int level, LadderKind kind, bool isOn)
            {
                return new LadderNode(level, kind, isOn ? LadderState.Reached : LadderState.Locked);
            }

            var nodes = new[]
            {
                Pick(PromotionPick.Branch, LadderKind.Branch),
                Gift(RunRules.SECOND_SLOT_LEVEL, LadderKind.SecondSlot, slots > RunRules.START_SLOTS),
                Gift(TraitRules.CLASS_UPGRADE_LEVEL, LadderKind.ClassUpgrade, rank >= TraitRules.CLASS_UPGRADE_LEVEL),
                Pick(PromotionPick.Upgrade, LadderKind.Upgrade),
                Gift(RunRules.THIRD_SLOT_LEVEL, LadderKind.ThirdSlot, slots >= RunRules.MAX_SLOTS),
                Pick(PromotionPick.Capstone, LadderKind.Capstone),
                Pick(PromotionPick.Ascension, LadderKind.Ascension),
                Gift(RunRules.LEGEND_LEVEL, LadderKind.Legend, rank >= RunRules.LEGEND_LEVEL && picks.IsMade(PromotionPick.Capstone)),
            };
            // No two milestones share a level, with or without the Drillmaster's early picks.
            Array.Sort(nodes, (a, b) => a.Level.CompareTo(b.Level));
            return nodes;
        }
    }
}
