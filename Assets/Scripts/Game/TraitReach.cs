using System;
using System.Collections.Generic;
using Autobattler.Run;
using Autobattler.Simulation;

namespace Autobattler
{
    /// <summary>
    /// The most different units of each trait a run can ever field: the catalog's units whose class is one of the run's
    /// classes (the dice's rotation). A breakpoint above it is out of reach this run.
    /// </summary>
    public sealed class TraitReach
    {
        private readonly Dictionary<Trait, int> most = new Dictionary<Trait, int>();

        /// <param name="units">Every unit the run could recruit, such as the catalog's units; copies of one name count once.</param>
        /// <param name="classes">The run's classes: only units of these can join.</param>
        public TraitReach(IEnumerable<UnitDefinition> units, IReadOnlyCollection<UnitClass> classes)
        {
            if (units == null)
            {
                throw new ArgumentNullException(nameof(units));
            }

            if (classes == null)
            {
                throw new ArgumentNullException(nameof(classes));
            }

            var seen = new HashSet<string>();
            foreach (UnitDefinition unit in units)
            {
                if (!IsInRotation(unit, classes) || !seen.Add(unit.Name))
                {
                    continue;
                }

                Add(Trait.Of((UnitClass)unit.ClassId));
                if (unit.Origin != UnitOrigin.None)
                {
                    Add(Trait.Of(unit.Origin));
                }
            }
        }

        /// <summary>The reach of a run that recruits from <paramref name="catalog"/>'s units with the dice's <paramref name="classes"/>.</summary>
        public static TraitReach FromCatalog(UnitCatalogAsset catalog, IReadOnlyCollection<UnitClass> classes)
        {
            var units = new List<UnitDefinition>(catalog.Units.Count);
            foreach (UnitAsset unit in catalog.Units)
            {
                units.Add(unit.ToDefinition());
            }

            return new TraitReach(units, classes);
        }

        /// <summary>How many different units of the trait the run can field at most.</summary>
        public int MostOf(Trait trait)
        {
            return most.TryGetValue(trait, out int count) ? count : 0;
        }

        private static bool IsInRotation(UnitDefinition unit, IReadOnlyCollection<UnitClass> classes)
        {
            if (unit.ClassId == UnitDefinition.NO_CLASS)
            {
                return false;
            }

            foreach (UnitClass unitClass in classes)
            {
                if ((int)unitClass == unit.ClassId)
                {
                    return true;
                }
            }

            return false;
        }

        private void Add(Trait trait)
        {
            most[trait] = MostOf(trait) + 1;
        }
    }
}
