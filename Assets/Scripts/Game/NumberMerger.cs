using System.Collections.Generic;

namespace Autobattler
{
    /// <summary>The kinds of number that merge separately: damage, healing, backstabs, shields, thorns, poison, burn and executes.</summary>
    public enum NumberKind
    {
        Damage,
        Heal,

        /// <summary>The double damage of a backstab, shown in its own colour.</summary>
        Backstab,

        /// <summary>A shield given to a unit.</summary>
        Shield,

        /// <summary>The part of a hit a shield took.</summary>
        Absorbed,

        /// <summary>The damage a Thorns unit returns to a melee attacker.</summary>
        Thorns,

        /// <summary>One pulse of a poison: a small green number.</summary>
        Poison,

        /// <summary>One pulse of a burn: a small orange number, merged apart from poison's.</summary>
        Burn,

        /// <summary>The double damage of a Deadeye on a hurt target, shown big in its own colour.</summary>
        Execute,

        /// <summary>The gold a player's Cutpurse earns with a killing blow.</summary>
        Gold,

        /// <summary>The HP a pulse of sudden death takes, in its own colour.</summary>
        SuddenDeath
    }

    /// <summary>One number that keeps ticking up: the total of the quick hits merged into it.</summary>
    public sealed class RunningTotal
    {
        internal RunningTotal(int total, float firstTime)
        {
            Total = total;
            FirstTime = firstTime;
            LastTime = firstTime;
        }

        public int Total { get; internal set; }

        /// <summary>When the number first appeared.</summary>
        public float FirstTime { get; }

        /// <summary>When the last hit joined it.</summary>
        public float LastTime { get; internal set; }

        /// <summary>Whatever the caller wants to hang on the total, such as the label that shows it.</summary>
        public object Display { get; set; }
    }

    /// <summary>The outcome of <see cref="NumberMerger.Add"/>: the number to show, and whether it is a new one.</summary>
    public readonly struct MergeResult
    {
        public MergeResult(RunningTotal number, bool isNew)
        {
            Number = number;
            IsNew = isNew;
        }

        public RunningTotal Number { get; }
        public bool IsNew { get; }
    }

    /// <summary>
    /// Decides which floating numbers merge. A hit joins its unit's running number of the same kind when the last hit
    /// on that number was less than <c>windowSeconds</c> ago and the number first appeared less than
    /// <c>maxRunningSeconds</c> ago; otherwise it starts a new running number. Crits never merge, and neither join
    /// nor break a running number. Damage and healing run separately. Times are real seconds.
    /// </summary>
    public sealed class NumberMerger
    {
        private readonly float windowSeconds;
        private readonly float maxRunningSeconds;
        private readonly Dictionary<(object Owner, NumberKind Kind), RunningTotal> running = new Dictionary<(object, NumberKind), RunningTotal>();

        public NumberMerger(float windowSeconds, float maxRunningSeconds)
        {
            this.windowSeconds = windowSeconds;
            this.maxRunningSeconds = maxRunningSeconds;
        }

        public MergeResult Add(object owner, NumberKind kind, int amount, bool isCrit, float now)
        {
            if (isCrit)
            {
                return new MergeResult(new RunningTotal(amount, now), true);
            }

            var key = (owner, kind);
            if (running.TryGetValue(key, out RunningTotal current) && now - current.LastTime < windowSeconds && now - current.FirstTime < maxRunningSeconds)
            {
                current.Total += amount;
                current.LastTime = now;
                return new MergeResult(current, false);
            }

            var created = new RunningTotal(amount, now);
            running[key] = created;
            return new MergeResult(created, true);
        }

        public void Clear()
        {
            running.Clear();
        }
    }
}
