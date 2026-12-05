using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// Draws what rewards hand out. Elites and the merchant offer higher-end gear, Masterwork and ability pieces, never
    /// plain normal ones: an elite's 3 free pieces (at least one of each) and the merchant's 2 Masterwork and 2 ability
    /// pieces. Both also offer special face cards. Events give a random unit of the run's classes or a random normal
    /// piece. The pieces of an offer differ whenever the catalog has enough.
    /// </summary>
    internal sealed class OfferRoller
    {
        private readonly List<CatalogEntry> units = new List<CatalogEntry>();
        private readonly List<GearCatalogEntry> normal;
        private readonly List<GearCatalogEntry> masterwork;
        private readonly List<GearCatalogEntry> ability;

        private static readonly FaceKind[] SPECIAL_FACES = { FaceKind.Gilded, FaceKind.Wild, FaceKind.Gold, FaceKind.Gear, FaceKind.Echo };

        public OfferRoller(UnitCatalog catalog, IEnumerable<UnitClass> classes, GearCatalog gear)
        {
            var rotation = new HashSet<UnitClass>(classes);
            foreach (CatalogEntry entry in catalog.Entries)
            {
                if (rotation.Contains(entry.Class))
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
        /// The Captain's offer: <see cref="RunRules.CAPTAIN_OFFERS"/> units of <see cref="RunRules.CAPTAIN_UNIT_TIER"/>, each of a
        /// different run class (fewer when fewer classes have such a unit).
        /// </summary>
        public CatalogEntry[] CaptainOffers(SeededRandom random)
        {
            var classes = new List<UnitClass>();
            foreach (CatalogEntry unit in units)
            {
                if (unit.Tier == RunRules.CAPTAIN_UNIT_TIER && !classes.Contains(unit.Class))
                {
                    classes.Add(unit.Class);
                }
            }

            List<UnitClass> picked = RandomPicks.Draw(classes, Math.Min(RunRules.CAPTAIN_OFFERS, classes.Count), random);
            var offers = new CatalogEntry[picked.Count];
            for (int i = 0; i < offers.Length; i++)
            {
                UnitClass unitClass = picked[i];
                List<CatalogEntry> ofClass = units.FindAll(unit => unit.Tier == RunRules.CAPTAIN_UNIT_TIER && unit.Class == unitClass);
                offers[i] = ofClass[random.NextInt(ofClass.Count)];
            }

            return offers;
        }

        /// <summary>One unit of the run's classes at any tier, or null when there are none.</summary>
        public CatalogEntry RandomUnit(SeededRandom random)
        {
            return units.Count == 0 ? null : units[random.NextInt(units.Count)];
        }

        /// <summary>
        /// <paramref name="count"/> special face cards at a price, each a random kind, all kinds equally likely among those
        /// the tray has room for (<see cref="DiceTray.HasRoomFor"/>: Gold and Gear drop out when every die is at its limit).
        /// </summary>
        public FaceOffer[] FaceOffers(DiceTray tray, SeededRandom random, int count, int price)
        {
            var kinds = new List<FaceKind>();
            foreach (FaceKind kind in SPECIAL_FACES)
            {
                if (tray.HasRoomFor(kind))
                {
                    kinds.Add(kind);
                }
            }

            var offers = new FaceOffer[count];
            for (int i = 0; i < offers.Length; i++)
            {
                offers[i] = new FaceOffer(kinds[random.NextInt(kinds.Count)], price);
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
