using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// A way of building a board: classes in the order a player buys them (the first is the front line). A board is built
    /// from the first catalog unit of each class, and <see cref="PurchasePath"/> lists the boards it grows through as gold
    /// is added: first one more 1-star unit at a time until the board is full, then every unit to 2 stars one by one in
    /// the same order, then to 3 stars.
    /// </summary>
    public sealed class ReferenceArchetype
    {
        private static readonly ReferenceArchetype[] ALL =
        {
            new ReferenceArchetype("Front line + damage", UnitClass.Paladin, UnitClass.Barbarian, UnitClass.Ranger, UnitClass.Rogue, UnitClass.Warlock, UnitClass.Cleric),
            new ReferenceArchetype("Caster-heavy", UnitClass.Paladin, UnitClass.Wizard, UnitClass.Warlock, UnitClass.Druid, UnitClass.Cleric, UnitClass.Ranger),
            new ReferenceArchetype("Mixed", UnitClass.Barbarian, UnitClass.Ranger, UnitClass.Cleric, UnitClass.Rogue, UnitClass.Wizard, UnitClass.Paladin),
            new ReferenceArchetype("1-gold core", UnitClass.Barbarian, UnitClass.Ranger, UnitClass.Warlock, UnitClass.Barbarian, UnitClass.Ranger, UnitClass.Warlock),
            new ReferenceArchetype("Bruisers", UnitClass.Barbarian, UnitClass.Paladin, UnitClass.Barbarian, UnitClass.Rogue, UnitClass.Barbarian, UnitClass.Ranger),
            new ReferenceArchetype("2 and 3 gold", UnitClass.Paladin, UnitClass.Rogue, UnitClass.Wizard, UnitClass.Druid, UnitClass.Cleric, UnitClass.Paladin),
        };

        private readonly UnitClass[] classes;

        public ReferenceArchetype(string name, params UnitClass[] classes)
        {
            Name = name;
            this.classes = (UnitClass[])classes.Clone();
        }

        public static IReadOnlyList<ReferenceArchetype> All => ALL;

        public string Name { get; }

        /// <summary>The boards this archetype grows through, from cheapest to dearest, for a board of at most this many units.</summary>
        public IEnumerable<BoardUnit[]> PurchasePath(UnitCatalog catalog, int boardSize)
        {
            var entries = new List<CatalogEntry>();
            foreach (UnitClass unitClass in classes)
            {
                CatalogEntry entry = FirstOfClass(catalog, unitClass);
                if (entry != null && entries.Count < boardSize)
                {
                    entries.Add(entry);
                }
            }

            var stars = new int[entries.Count];
            for (int count = 1; count <= entries.Count; count++)
            {
                stars[count - 1] = 1;
                yield return Board(entries, stars, count);
            }

            for (int star = 2; star <= SimulationRules.MAX_STAR_LEVEL; star++)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    stars[i] = star;
                    yield return Board(entries, stars, entries.Count);
                }
            }
        }

        private static CatalogEntry FirstOfClass(UnitCatalog catalog, UnitClass unitClass)
        {
            foreach (CatalogEntry entry in catalog.Entries)
            {
                if (entry.Class == unitClass)
                {
                    return entry;
                }
            }

            return null;
        }

        private static BoardUnit[] Board(List<CatalogEntry> entries, int[] stars, int count)
        {
            var board = new BoardUnit[count];
            for (int i = 0; i < count; i++)
            {
                board[i] = new BoardUnit(entries[i], stars[i]);
            }

            return board;
        }
    }
}
