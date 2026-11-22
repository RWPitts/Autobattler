using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>What taking a bought unit into the roster did: where it landed (none when it merged at once) and every merge it caused.</summary>
    internal readonly struct AddOutcome
    {
        public AddOutcome(Slot? landed, IReadOnlyList<MergeInfo> merges)
        {
            Landed = landed;
            Merges = merges;
        }

        public Slot? Landed { get; }
        public IReadOnlyList<MergeInfo> Merges { get; }
    }
}
