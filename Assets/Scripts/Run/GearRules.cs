namespace Autobattler.Run
{
    /// <summary>Whether a gear action of the prep screen would work, and the reason when it would not. Changes nothing.</summary>
    internal static class GearRules
    {
        /// <summary>Putting the Armory piece at <paramref name="armoryIndex"/> on the unit in <paramref name="unit"/>.</summary>
        public static PrepResult CheckEquip(Roster roster, Armory armory, int armoryIndex, Slot unit)
        {
            if (!armory.Has(armoryIndex))
            {
                return PrepResult.InvalidGear;
            }

            PrepResult? refused = CheckWearer(roster, unit, out OwnedUnit wearer);
            return refused ?? FreeSlot(wearer);
        }

        /// <summary>Taking the piece at <paramref name="gearIndex"/> off the unit in <paramref name="unit"/>, back to the Armory.</summary>
        public static PrepResult CheckUnequip(Roster roster, Slot unit, int gearIndex)
        {
            return CheckWorn(roster, unit, gearIndex) ?? PrepResult.Ok;
        }

        /// <summary>Moving the piece at <paramref name="gearIndex"/> of the unit in <paramref name="from"/> straight onto the unit in <paramref name="to"/>.</summary>
        public static PrepResult CheckMove(Roster roster, Slot from, int gearIndex, Slot to)
        {
            PrepResult? refused = CheckWorn(roster, from, gearIndex);
            if (refused.HasValue)
            {
                return refused.Value;
            }

            refused = CheckWearer(roster, to, out OwnedUnit wearer);
            if (refused.HasValue)
            {
                return refused.Value;
            }

            return from.Equals(to) ? PrepResult.InvalidGear : FreeSlot(wearer);
        }

        /// <summary>Selling the Armory piece at <paramref name="armoryIndex"/>.</summary>
        public static PrepResult CheckSell(Armory armory, int armoryIndex)
        {
            return armory.Has(armoryIndex) ? PrepResult.Ok : PrepResult.InvalidGear;
        }

        private static PrepResult? CheckWorn(Roster roster, Slot unit, int gearIndex)
        {
            PrepResult? refused = CheckWearer(roster, unit, out OwnedUnit wearer);
            if (refused.HasValue)
            {
                return refused;
            }

            return gearIndex >= 0 && gearIndex < wearer.Gear.Count ? (PrepResult?)null : PrepResult.InvalidGear;
        }

        /// <summary>Null when the slot holds a unit; otherwise why it can't wear anything.</summary>
        private static PrepResult? CheckWearer(Roster roster, Slot slot, out OwnedUnit wearer)
        {
            wearer = null;
            PrepResult check = Roster.Validate(slot);
            if (check != PrepResult.Ok)
            {
                return check;
            }

            wearer = roster.Get(slot);
            return wearer == null ? PrepResult.EmptySlot : (PrepResult?)null;
        }

        private static PrepResult FreeSlot(OwnedUnit wearer)
        {
            return wearer.HasFreeSlot ? PrepResult.Ok : PrepResult.NoFreeGearSlot;
        }
    }
}
