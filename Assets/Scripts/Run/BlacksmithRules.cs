using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The blacksmith's work on the player's gear: whether two pieces can be combined or sacrificed, and putting the new
    /// piece in the first piece's place while the second piece goes; and whether a die face can be gilded. The phase and the
    /// random piece are the run's part.
    /// </summary>
    internal static class BlacksmithRules
    {
        /// <summary>Combining: two normal pieces at different locations, and <see cref="RunRules.COMBINE_COST"/> gold.</summary>
        public static RunResult CheckCombine(PrepState prep, GearLocation first, GearLocation second)
        {
            RunResult picked = CheckPair(prep, first, second, out OwnedGear a, out OwnedGear b);
            if (picked != RunResult.Ok)
            {
                return picked;
            }

            if (!IsNormal(prep.Gear, a) || !IsNormal(prep.Gear, b))
            {
                return RunResult.CannotCombine;
            }

            return prep.Gold < RunRules.COMBINE_COST ? RunResult.NotEnoughGold : RunResult.Ok;
        }

        /// <summary>Gilding: a plain Class face of the tray (0 to 17) and <see cref="RunRules.GILD_COST"/> gold.</summary>
        public static RunResult CheckGild(PrepState prep, int face)
        {
            if (!prep.Dice.CanPlace(FaceKind.Gilded, face))
            {
                return RunResult.InvalidChoice;
            }

            return prep.Gold < RunRules.GILD_COST ? RunResult.NotEnoughGold : RunResult.Ok;
        }

        /// <summary>Sacrificing: any two pieces at different locations, when the catalog has a normal piece to give back.</summary>
        public static RunResult CheckSacrifice(PrepState prep, GearLocation first, GearLocation second)
        {
            RunResult picked = CheckPair(prep, first, second, out _, out _);
            if (picked != RunResult.Ok)
            {
                return picked;
            }

            return prep.Gear.OfKind(GearKind.Normal).Count > 0 ? RunResult.Ok : RunResult.InvalidChoice;
        }

        /// <summary>The piece combined from the pieces at two locations (<see cref="CheckCombine"/> must be Ok).</summary>
        public static OwnedGear CombinationOf(PrepState prep, GearLocation first, GearLocation second)
        {
            return OwnedGear.Combined(PieceAt(prep, first).Value.Id, PieceAt(prep, second).Value.Id);
        }

        /// <summary>Puts <paramref name="made"/> where the first piece was and takes the second piece away, then raises the prep's change.</summary>
        public static void Replace(PrepState prep, GearLocation first, GearLocation second, OwnedGear made)
        {
            if (first.IsWorn)
            {
                prep.Roster.Get(first.Unit).ReplaceAt(first.Index, made);
            }
            else
            {
                prep.Armory.ReplaceAt(first.Index, made);
            }

            if (second.IsWorn)
            {
                prep.Roster.Get(second.Unit).TakeOff(second.Index);
            }
            else
            {
                prep.Armory.TakeAt(second.Index);
            }

            prep.NotifyUnitsChanged();
        }

        /// <summary>The location of every piece the player owns: the Armory in order, then each unit's worn gear (bench, then board).</summary>
        public static List<GearLocation> AllLocations(PrepState prep)
        {
            var locations = new List<GearLocation>();
            for (int i = 0; i < prep.Armory.Pieces.Count; i++)
            {
                locations.Add(GearLocation.InArmory(i));
            }

            foreach ((Slot slot, OwnedUnit unit) in prep.Roster.Occupied())
            {
                for (int i = 0; i < unit.Gear.Count; i++)
                {
                    locations.Add(GearLocation.Worn(slot, i));
                }
            }

            return locations;
        }

        /// <summary>The piece at a location, or null when there is none (no such index, or no unit in the slot).</summary>
        public static OwnedGear? PieceAt(PrepState prep, GearLocation location)
        {
            if (!location.IsWorn)
            {
                return prep.Armory.Has(location.Index) ? prep.Armory.Pieces[location.Index] : (OwnedGear?)null;
            }

            if (Roster.Validate(location.Unit) != PrepResult.Ok)
            {
                return null;
            }

            OwnedUnit wearer = prep.Roster.Get(location.Unit);
            bool worn = wearer != null && location.Index >= 0 && location.Index < wearer.Gear.Count;
            return worn ? wearer.Gear[location.Index] : (OwnedGear?)null;
        }

        private static RunResult CheckPair(PrepState prep, GearLocation first, GearLocation second, out OwnedGear a, out OwnedGear b)
        {
            OwnedGear? pieceA = PieceAt(prep, first);
            OwnedGear? pieceB = PieceAt(prep, second);
            a = pieceA ?? default;
            b = pieceB ?? default;
            if (!pieceA.HasValue || !pieceB.HasValue)
            {
                return RunResult.InvalidGear;
            }

            return first.Equals(second) ? RunResult.SameGear : RunResult.Ok;
        }

        private static bool IsNormal(GearCatalog gear, OwnedGear piece)
        {
            GearCatalogEntry entry = gear.Find(piece);
            return entry != null && entry.Kind == GearKind.Normal;
        }
    }
}
