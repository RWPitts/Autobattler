using System;
using System.Collections.Generic;
using Autobattler.Run;
using Autobattler.Simulation;

namespace Autobattler
{
    /// <summary>How the traits panel shows one breakpoint of a trait.</summary>
    public enum BreakpointState
    {
        /// <summary>The board has enough units of the trait: its effect is on.</summary>
        Reached,

        /// <summary>The first breakpoint not reached yet: the one to aim for.</summary>
        Next,

        /// <summary>Reachable this run, but after the next one.</summary>
        Later,

        /// <summary>The run's classes can't field enough units of the trait.</summary>
        OutOfReach
    }

    /// <summary>One row of the traits panel: a trait with at least one unit on the board.</summary>
    public sealed class TraitRow
    {
        public TraitRow(Trait trait, int count, IReadOnlyList<BreakpointState> states, IReadOnlyList<string> unitNameKeys)
        {
            Trait = trait;
            Count = count;
            States = states;
            UnitNameKeys = unitNameKeys;
        }

        public Trait Trait { get; }

        /// <summary>How many different units of the trait the board has.</summary>
        public int Count { get; }

        /// <summary>One state per breakpoint, the first breakpoint first.</summary>
        public IReadOnlyList<BreakpointState> States { get; }

        /// <summary>The name text keys of the units that count, each name once, in board order.</summary>
        public IReadOnlyList<string> UnitNameKeys { get; }

        /// <summary>How many breakpoints are reached: 0 (none), 1 (the first) or 2 (both).</summary>
        public int ReachedCount
        {
            get
            {
                int reached = 0;
                foreach (BreakpointState state in States)
                {
                    if (state == BreakpointState.Reached)
                    {
                        reached++;
                    }
                }

                return reached;
            }
        }
    }

    /// <summary>
    /// Builds the traits panel's rows from a team: one per class and origin with a unit on the board, traits at a
    /// breakpoint first (the higher one first), then by count. No Unity UI here, so it can be tested.
    /// </summary>
    public static class TraitList
    {
        private static readonly Trait[] allTraits = BuildAllTraits();

        /// <summary>Every trait a player's board can show: the run classes (never Monster) and the origins (never None).</summary>
        public static IReadOnlyList<Trait> AllTraits => allTraits;

        public static List<TraitRow> Build(TeamSetup team, TraitReach reach)
        {
            if (team == null)
            {
                throw new ArgumentNullException(nameof(team));
            }

            if (reach == null)
            {
                throw new ArgumentNullException(nameof(reach));
            }

            TraitCounts counts = TraitCounts.For(team);
            var rows = new List<TraitRow>();
            foreach (Trait trait in allTraits)
            {
                int count = trait.IsClass ? counts.ClassCount((int)trait.Class) : counts.OriginCount(trait.Origin);
                if (count > 0)
                {
                    rows.Add(new TraitRow(trait, count, StatesOf(trait, count, reach.MostOf(trait)), NamesOf(trait, team)));
                }
            }

            // Stable: rows of equal standing keep the classes-then-origins order.
            var ordered = new List<TraitRow>(rows);
            ordered.Sort((a, b) =>
            {
                int byReached = b.ReachedCount.CompareTo(a.ReachedCount);
                if (byReached != 0)
                {
                    return byReached;
                }

                int byCount = b.Count.CompareTo(a.Count);
                return byCount != 0 ? byCount : rows.IndexOf(a).CompareTo(rows.IndexOf(b));
            });
            return ordered;
        }

        private static BreakpointState[] StatesOf(Trait trait, int count, int most)
        {
            var states = new BreakpointState[Trait.BREAKPOINT_COUNT];
            bool nextGiven = false;
            for (int i = 0; i < states.Length; i++)
            {
                int breakpoint = trait.Breakpoint(i);
                if (count >= breakpoint)
                {
                    states[i] = BreakpointState.Reached;
                }
                else if (breakpoint > most)
                {
                    states[i] = BreakpointState.OutOfReach;
                }
                else
                {
                    states[i] = nextGiven ? BreakpointState.Later : BreakpointState.Next;
                    nextGiven = true;
                }
            }

            return states;
        }

        private static List<string> NamesOf(Trait trait, TeamSetup team)
        {
            var names = new List<string>();
            foreach (UnitPlacement placement in team.Placements)
            {
                string name = placement.Definition.Name;
                if (trait.IsOn(placement.Definition) && !names.Contains(name))
                {
                    names.Add(name);
                }
            }

            return names;
        }

        private static Trait[] BuildAllTraits()
        {
            var traits = new List<Trait>();
            for (int i = 0; i < RunRules.CLASS_COUNT; i++)
            {
                traits.Add(Trait.Of((UnitClass)i));
            }

            foreach (UnitOrigin origin in (UnitOrigin[])Enum.GetValues(typeof(UnitOrigin)))
            {
                if (origin != UnitOrigin.None)
                {
                    traits.Add(Trait.Of(origin));
                }
            }

            return traits.ToArray();
        }
    }
}
