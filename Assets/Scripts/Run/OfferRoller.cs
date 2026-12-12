using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// Draws what rewards hand out. Elites and the merchant offer higher-end gear, Masterwork and ability pieces, never
    /// plain normal ones: an elite's 3 free pieces (at least one of each) and the merchant's 2 Masterwork and 2 ability
    /// pieces. Both also offer earned face cards. Events give a random unit of the run's classes from the Act's pool or a
    /// random normal piece. The pieces of an offer differ whenever the catalog has enough.
    /// </summary>
    internal sealed class OfferRoller
    {
        private readonly List<CatalogEntry> units = new List<CatalogEntry>();
        private readonly List<UnitClass> classes;
        private readonly List<GearCatalogEntry> normal;
        private readonly List<GearCatalogEntry> masterwork;
        private readonly List<GearCatalogEntry> ability;

        /// <summary>The kinds of face card: the earned faces that need no camp (the plain Class face stays the camp's).</summary>
        private static readonly FaceKind[] FACE_CARD_KINDS = { FaceKind.Gilded, FaceKind.Wild, FaceKind.Echo, FaceKind.BigTraining };

        public OfferRoller(UnitCatalog catalog, IEnumerable<UnitClass> classes, GearCatalog gear)
        {
            this.classes = new List<UnitClass>(classes);
            foreach (CatalogEntry entry in catalog.Entries)
            {
                if (this.classes.Contains(entry.Class))
                {
                    units.Add(entry);
                }
            }

            normal = gear.OfKind(GearKind.Normal);
            masterwork = gear.OfKind(GearKind.Masterwork);
            ability = gear.OfKind(GearKind.Ability);
        }

        /// <summary>
        /// <paramref name="count"/> different free pieces in a random order (3, or 4 with Bounty Hunter): one Masterwork, one
        /// ability piece, and the rest of either (fewer when the catalog has fewer higher-end pieces).
        /// </summary>
        public GearOffer[] EliteOffers(SeededRandom random, int count)
        {
            var picks = new List<GearCatalogEntry>();
            picks.AddRange(RandomPicks.Draw(masterwork, 1, random));
            picks.AddRange(RandomPicks.Draw(ability, 1, random));

            var rest = new List<GearCatalogEntry>(masterwork);
            rest.AddRange(ability);
            rest.RemoveAll(picks.Contains);
            int missing = Math.Min(count - picks.Count, rest.Count);
            picks.AddRange(RandomPicks.Draw(rest, missing, random));

            RandomPicks.Shuffle(picks, random);
            return ToOffers(picks, entry => 0);
        }

        /// <summary><see cref="RunRules.MERCHANT_MASTERWORK_PIECES"/> Masterwork pieces, then <see cref="RunRules.MERCHANT_ABILITY_PIECES"/> ability pieces, each at its price.</summary>
        public GearOffer[] MerchantOffers(SeededRandom random)
        {
            List<GearCatalogEntry> picks = RandomPicks.Draw(masterwork, RunRules.MERCHANT_MASTERWORK_PIECES, random);
            picks.AddRange(RandomPicks.Draw(ability, RunRules.MERCHANT_ABILITY_PIECES, random));
            return ToOffers(picks, entry => entry.Price);
        }

        /// <summary>
        /// The Captain's offer: one unit of each of the run's classes (<see cref="RunRules.ROTATION_CLASS_COUNT"/>), in class
        /// order, drawn from the Act's pool (a class with no unit in it offers none).
        /// </summary>
        public CatalogEntry[] CaptainOffers(SeededRandom random, int act)
        {
            var offers = new List<CatalogEntry>();
            foreach (UnitClass unitClass in classes)
            {
                List<CatalogEntry> ofClass = units.FindAll(unit => unit.Class == unitClass && unit.IsInPool(act));
                if (ofClass.Count > 0)
                {
                    offers.Add(ofClass[random.NextInt(ofClass.Count)]);
                }
            }

            return offers.ToArray();
        }

        /// <summary>One unit of the run's classes from the Act's pool, or null when there are none.</summary>
        public CatalogEntry RandomUnit(SeededRandom random, int act)
        {
            List<CatalogEntry> pool = units.FindAll(unit => unit.IsInPool(act));
            return pool.Count == 0 ? null : pool[random.NextInt(pool.Count)];
        }

        /// <summary>Whether a face card can be of this kind: Gilded, Wild, Echo or Big Training.</summary>
        public static bool IsFaceCardKind(FaceKind kind)
        {
            return Array.IndexOf(FACE_CARD_KINDS, kind) >= 0;
        }

        /// <summary><paramref name="count"/> face cards at a price, each a random kind: Gilded, Wild, Echo or Big Training, equally likely.</summary>
        public FaceOffer[] FaceOffers(SeededRandom random, int count, int price)
        {
            var offers = new FaceOffer[count];
            for (int i = 0; i < offers.Length; i++)
            {
                offers[i] = new FaceOffer(FACE_CARD_KINDS[random.NextInt(FACE_CARD_KINDS.Length)], price);
            }

            return offers;
        }

        /// <summary>One normal piece, or null when the catalog has none.</summary>
        public OwnedGear? RandomNormalGear(SeededRandom random)
        {
            return normal.Count == 0 ? (OwnedGear?)null : normal[random.NextInt(normal.Count)].Owned;
        }

        private static GearOffer[] ToOffers(List<GearCatalogEntry> picks, Func<GearCatalogEntry, int> priceOf)
        {
            var offers = new GearOffer[picks.Count];
            for (int i = 0; i < offers.Length; i++)
            {
                offers[i] = new GearOffer(picks[i], priceOf(picks[i]));
            }

            return offers;
        }
    }
}
