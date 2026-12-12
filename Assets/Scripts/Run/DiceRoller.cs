using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// Rolls for the Recruit dice: a face uniformly, then a unit uniformly from the catalog units of the face's class in
    /// the Act's pool (<see cref="CatalogEntry.IsInPool"/>).
    /// </summary>
    internal sealed class DiceRoller
    {
        private readonly Dictionary<UnitClass, List<CatalogEntry>> unitsByClass = new Dictionary<UnitClass, List<CatalogEntry>>();
        private readonly List<UnitClass> classes;

        public DiceRoller(UnitCatalog catalog, IEnumerable<UnitClass> classes)
        {
            this.classes = new List<UnitClass>(classes);
            foreach (UnitClass unitClass in this.classes)
            {
                unitsByClass[unitClass] = new List<CatalogEntry>();
            }

            foreach (CatalogEntry entry in catalog.Entries)
            {
                if (unitsByClass.TryGetValue(entry.Class, out List<CatalogEntry> units))
                {
                    units.Add(entry);
                }
            }
        }

        /// <summary>The face (0 to 5) a die lands on.</summary>
        public int RollFace(SeededRandom random)
        {
            return random.NextInt(RunRules.DIE_FACES);
        }

        /// <summary>One of the run's classes, each equally likely (a Wild alone, an Echo with no units owned).</summary>
        public UnitClass RollClass(SeededRandom random)
        {
            return classes[random.NextInt(classes.Count)];
        }

        /// <summary>A unit of a class from the Act's pool, each equally likely; null when the class has none.</summary>
        public CatalogEntry RollUnit(UnitClass unitClass, int act, SeededRandom random)
        {
            if (!unitsByClass.TryGetValue(unitClass, out List<CatalogEntry> units))
            {
                return null;
            }

            int inPool = 0;
            foreach (CatalogEntry unit in units)
            {
                inPool += unit.IsInPool(act) ? 1 : 0;
            }

            if (inPool == 0)
            {
                return null;
            }

            int pick = random.NextInt(inPool);
            foreach (CatalogEntry unit in units)
            {
                if (unit.IsInPool(act) && pick-- == 0)
                {
                    return unit;
                }
            }

            return null;
        }
    }
}
