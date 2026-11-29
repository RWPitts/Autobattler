using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>The cheapest reference board found that beats a group, and the archetype it came from.</summary>
    public sealed class ReferenceWin
    {
        public ReferenceWin(ReferenceArchetype archetype, IReadOnlyList<BoardUnit> board)
        {
            Archetype = archetype;
            Board = board;
            foreach (BoardUnit unit in board)
            {
                TierPoints += unit.TierPoints;
            }
        }

        public ReferenceArchetype Archetype { get; }
        public IReadOnlyList<BoardUnit> Board { get; }
        public int TierPoints { get; }
    }
}
