using System.Collections.Generic;
using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// A unit's gear slots as small pips (GDD item 17, prep only): one per slot, filled for each worn piece and tinted by
    /// its kind (normal, Masterwork gold, ability purple, combined teal), dark for a free slot.
    /// </summary>
    public static class GearPips
    {
        private const string PIP_CLASS = "gear-pip";
        private const string FILLED_CLASS = "gear-pip--filled";

        /// <summary>The kind of each piece the unit wears, in slot order.</summary>
        public static List<GearKind> WornKinds(OwnedUnit unit, GearCatalog catalog)
        {
            var kinds = new List<GearKind>(unit.Gear.Count);
            foreach (OwnedGear piece in unit.Gear)
            {
                kinds.Add(catalog.Find(piece)?.Kind ?? GearKind.Normal);
            }

            return kinds;
        }

        /// <summary>Fills a UI holder with one pip per slot of the unit.</summary>
        public static void Show(VisualElement holder, OwnedUnit unit, GearCatalog catalog)
        {
            holder.Clear();
            List<GearKind> worn = WornKinds(unit, catalog);
            for (int i = 0; i < unit.Slots; i++)
            {
                var pip = new VisualElement { pickingMode = PickingMode.Ignore };
                pip.AddToClassList(PIP_CLASS);
                if (i < worn.Count)
                {
                    pip.AddToClassList(FILLED_CLASS);
                    pip.AddToClassList(GearPictures.KindClass(worn[i]));
                }

                holder.Add(pip);
            }
        }

        public static void Clear(VisualElement holder)
        {
            holder.Clear();
        }
    }
}
