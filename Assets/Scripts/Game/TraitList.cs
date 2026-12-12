using System;
using System.Collections.Generic;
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

        /// <summary>The run's classes can't field enough units of the origin.</summary>
        OutOfReach
    }

    /// <summary>One row of the traits panel: an origin with at least one unit on the board.</summary>
    public sealed class TraitRow
    {
        public TraitRow(UnitOrigin origin, int count, IReadOnlyList<BreakpointState> states, IReadOnlyList<string> unitNameKeys)
        {
            Origin = origin;
            Count = count;
            States = states;
            UnitNameKeys = unitNameKeys;
        }

        public UnitOrigin Origin { get; }

        /// <summary>How many different units of the origin the board has.</summary>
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
    /// Builds the traits panel's rows from a team: one per origin with a unit on the board (classes have no row: each unit has its
    /// class's rule itself), origins at a breakpoint first (the higher one first), then by count. No Unity UI here, so it can be tested.
    /// </summary>
    public static class TraitList
    {
        /// <summary>The number of breakpoints every origin has.</summary>
        public const int BREAKPOINT_COUNT = 2;

        private static readonly UnitOrigin[] allOrigins = BuildAllOrigins();

        /// <summary>Every origin a player's board can show (never None).</summary>
        public static IReadOnlyList<UnitOrigin> AllOrigins => allOrigins;

        /// <summary>The breakpoint at <paramref name="index"/>: 0 is <see cref="TraitRules.ORIGIN_SMALL"/>, 1 is <see cref="TraitRules.ORIGIN_FULL"/>.</summary>
        public static int BreakpointOf(int index)
        {
            return index == 0 ? TraitRules.ORIGIN_SMALL : TraitRules.ORIGIN_FULL;
        }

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
            foreach (UnitOrigin origin in allOrigins)
            {
                int count = counts.OriginCount(origin);
                if (count > 0)
                {
                    rows.Add(new TraitRow(origin, count, StatesOf(count, reach.MostOf(origin)), NamesOf(origin, team)));
                }
            }

            // Stable: rows of equal standing keep the origins' order.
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

        private static BreakpointState[] StatesOf(int count, int most)
        {
            var states = new BreakpointState[BREAKPOINT_COUNT];
            bool nextGiven = false;
            for (int i = 0; i < states.Length; i++)
            {
                int breakpoint = BreakpointOf(i);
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

        private static List<string> NamesOf(UnitOrigin origin, TeamSetup team)
        {
            var names = new List<string>();
            foreach (UnitPlacement placement in team.Placements)
            {
                string name = placement.Definition.Name;
                if (placement.Definition.Origin == origin && !names.Contains(name))
                {
                    names.Add(name);
                }
            }

            return names;
        }

        private static UnitOrigin[] BuildAllOrigins()
        {
            var origins = new List<UnitOrigin>();
            foreach (UnitOrigin origin in (UnitOrigin[])Enum.GetValues(typeof(UnitOrigin)))
            {
                if (origin != UnitOrigin.None)
                {
                    origins.Add(origin);
                }
            }

            return origins.ToArray();
        }
    }
}
