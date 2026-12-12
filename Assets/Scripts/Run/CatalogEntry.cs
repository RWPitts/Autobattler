using System;
using System.Linq;

namespace Autobattler.Run
{
    /// <summary>One kind of unit the dice can show: its catalog id, the Act it first joins the pool in (1 to 9), class, and which promotion options it has data for.</summary>
    public sealed class CatalogEntry
    {
        /// <param name="options">Which promotion options have data; null for <see cref="PromotionOptions.Default"/>.</param>
        public CatalogEntry(string id, int firstAct, UnitClass unitClass, PromotionOptions options = null)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("A catalog entry needs an id.", nameof(id));
            }

            if (firstAct < 1 || firstAct > RunRules.ACT_COUNT)
            {
                throw new ArgumentOutOfRangeException(nameof(firstAct));
            }

            Id = id;
            FirstAct = firstAct;
            Class = unitClass;
            Options = options ?? PromotionOptions.Default;
        }

        public string Id { get; }

        /// <summary>The first Act (1 to 9) whose pool has this unit; it stays in the pool of every later Act.</summary>
        public int FirstAct { get; }

        public UnitClass Class { get; }
        public PromotionOptions Options { get; }

        /// <summary>Whether Ascension may offer the unit this class's rule: never its own.</summary>
        public bool CanAscendTo(UnitClass unitClass)
        {
            return unitClass != Class && Options.Ascensions.Contains(unitClass);
        }

        /// <summary>Whether the unit is in the pool of an Act: the one rule every draw uses (dice, Captain, events, the Balance Report).</summary>
        public bool IsInPool(int act)
        {
            return FirstAct <= act;
        }
    }
}
