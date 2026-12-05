using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>When a boon pick is due and which boons it offers.</summary>
    internal static class BoonPicks
    {
        /// <summary>
        /// Whether a boon pick is due on returning to the map from a stop of <paramref name="floorLeft"/>: pick 1 after
        /// <see cref="RunRules.FIRST_BOON_PICK_FLOOR"/>, pick 2 after the first elite win or after
        /// <see cref="RunRules.SECOND_BOON_PICK_FLOOR"/>, whichever comes first, and pick 3 after
        /// <see cref="RunRules.THIRD_BOON_PICK_FLOOR"/>.
        /// </summary>
        public static bool IsDue(int picksDone, int floorLeft, bool eliteWon)
        {
            switch (picksDone)
            {
                case 0:
                    return floorLeft >= RunRules.FIRST_BOON_PICK_FLOOR;
                case 1:
                    return eliteWon || floorLeft >= RunRules.SECOND_BOON_PICK_FLOOR;
                case 2:
                    return floorLeft >= RunRules.THIRD_BOON_PICK_FLOOR;
                default:
                    return false;
            }
        }

        /// <summary>Whether a boon may be taken as the next pick: not taken yet, and fit for the first pick when no boon is taken.</summary>
        public static bool CanOffer(RunBonuses bonuses, BoonKind boon)
        {
            return !bonuses.Has(boon) && (bonuses.Boons.Count > 0 || boon.FitsFirstPick());
        }

        /// <summary>Whether a boon may be on offer now: <see cref="CanOffer(RunBonuses, BoonKind)"/>, and Fortune only while a die holds a Gold face.</summary>
        public static bool CanOffer(RunBonuses bonuses, DiceTray tray, BoonKind boon)
        {
            return CanOffer(bonuses, boon) && (boon != BoonKind.Fortune || tray.CountFaces(FaceKind.Gold) > 0);
        }

        /// <summary>
        /// <see cref="RunRules.BOON_OFFERS"/> different boons for the next pick (fewer when the pool has fewer), avoiding the
        /// boons of <paramref name="avoid"/> (a reroll's current cards) while the pool has enough others.
        /// </summary>
        public static BoonKind[] Offer(RunBonuses bonuses, DiceTray tray, SeededRandom random, IReadOnlyList<BoonKind> avoid)
        {
            var fresh = new List<BoonKind>();
            var avoided = new List<BoonKind>();
            foreach (BoonKind boon in BoonKinds.ALL)
            {
                if (CanOffer(bonuses, tray, boon))
                {
                    (Contains(avoid, boon) ? avoided : fresh).Add(boon);
                }
            }

            List<BoonKind> picks = RandomPicks.Draw(fresh, Math.Min(RunRules.BOON_OFFERS, fresh.Count), random);
            int missing = Math.Min(RunRules.BOON_OFFERS - picks.Count, avoided.Count);
            picks.AddRange(RandomPicks.Draw(avoided, missing, random));
            return picks.ToArray();
        }

        private static bool Contains(IReadOnlyList<BoonKind> boons, BoonKind boon)
        {
            for (int i = 0; i < boons.Count; i++)
            {
                if (boons[i] == boon)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
