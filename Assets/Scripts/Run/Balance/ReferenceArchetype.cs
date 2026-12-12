using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>
    /// A way of building a board: classes in the order a player recruits them (the first is the front line). A board is built
    /// from the first unit of each class in the Act's pool, and <see cref="PurchasePath"/> lists the boards it grows through as claims
    /// is added: first one more unit at a time until the board is full, then one training copy per unit, round after round.
    /// </summary>
    public sealed class ReferenceArchetype
    {
        /// <summary>The most training copies a unit gets on a purchase path (more than any board needs to reach the top rank).</summary>
        private const int MAX_COPIES = 20;

        private static readonly ReferenceArchetype[] ALL =
        {
            new ReferenceArchetype("Front line + damage", UnitClass.Paladin, UnitClass.Barbarian, UnitClass.Ranger, UnitClass.Rogue, UnitClass.Warlock, UnitClass.Cleric),
            new ReferenceArchetype("Caster-heavy", UnitClass.Paladin, UnitClass.Wizard, UnitClass.Warlock, UnitClass.Druid, UnitClass.Cleric, UnitClass.Ranger),
            new ReferenceArchetype("Mixed", UnitClass.Barbarian, UnitClass.Ranger, UnitClass.Cleric, UnitClass.Rogue, UnitClass.Wizard, UnitClass.Paladin),
            new ReferenceArchetype("Damage trio", UnitClass.Barbarian, UnitClass.Ranger, UnitClass.Warlock, UnitClass.Barbarian, UnitClass.Ranger, UnitClass.Warlock),
            new ReferenceArchetype("Bruisers", UnitClass.Barbarian, UnitClass.Paladin, UnitClass.Barbarian, UnitClass.Rogue, UnitClass.Barbarian, UnitClass.Ranger),
            new ReferenceArchetype("Paladin, Rogue and Wizard", UnitClass.Paladin, UnitClass.Rogue, UnitClass.Wizard, UnitClass.Druid, UnitClass.Cleric, UnitClass.Paladin),
        };

        private readonly UnitClass[] classes;

        public ReferenceArchetype(string name, params UnitClass[] classes)
        {
            Name = name;
            this.classes = (UnitClass[])classes.Clone();
        }

        public static IReadOnlyList<ReferenceArchetype> All => ALL;

        public string Name { get; }

        /// <summary>
        /// The boards this archetype grows through, from cheapest to dearest, for a board of at most this many units.
        /// Every unit has already earned <paramref name="fightXp"/> XP in fights (what a unit fielded since floor 1 has).
        /// </summary>
        public IEnumerable<BoardUnit[]> PurchasePath(UnitCatalog catalog, int boardSize, int fightXp)
        {
            var entries = new List<CatalogEntry>();
            foreach (UnitClass unitClass in classes)
            {
                CatalogEntry entry = FirstInPool(catalog, unitClass);
                if (entry != null && entries.Count < boardSize)
                {
                    entries.Add(entry);
                }
            }

            var copies = new int[entries.Count];
            for (int count = 1; count <= entries.Count; count++)
            {
                yield return Board(entries, copies, count, fightXp);
            }

            for (int copy = 1; copy <= MAX_COPIES; copy++)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    copies[i] = copy;
                    yield return Board(entries, copies, entries.Count, fightXp);
                }
            }
        }

        /// <summary>The strongest board on the purchase path worth at most <paramref name="claims"/>: the board a player who put them all into this archetype has. Null when even the first board is worth more.</summary>
        public BoardUnit[] BoardWithin(UnitCatalog catalog, int boardSize, int fightXp, int claims)
        {
            BoardUnit[] best = null;
            foreach (BoardUnit[] board in PurchasePath(catalog, boardSize, fightXp))
            {
                if (new ReferenceWin(this, board).Claims > claims)
                {
                    break;
                }

                best = board;
            }

            return best;
        }

        private static CatalogEntry FirstInPool(UnitCatalog catalog, UnitClass unitClass)
        {
            foreach (CatalogEntry entry in catalog.Entries)
            {
                if (entry.Class == unitClass && entry.IsInPool(RunRules.CURRENT_ACT))
                {
                    return entry;
                }
            }

            return null;
        }

        private static BoardUnit[] Board(List<CatalogEntry> entries, int[] copies, int count, int fightXp)
        {
            var board = new BoardUnit[count];
            for (int i = 0; i < count; i++)
            {
                board[i] = BoardUnit.Trained(entries[i], copies[i], fightXp);
            }

            return board;
        }
    }
}
