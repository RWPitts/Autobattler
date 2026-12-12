using System;
using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>
    /// Reads the leader and boon parts of a run's save: the leader and the boons taken (rebuilt before the prep state, which
    /// follows them), the open leader pick with the Captain's units, the open boon pick and the Long Rest camp's choices,
    /// refusing values the rules could not have produced.
    /// </summary>
    internal static class RunPicksCodec
    {
        public static RunBonuses ReadBonuses(RunSaveData data)
        {
            var bonuses = new RunBonuses();
            if (data.hasLeader)
            {
                RunSaveException.Require(Enum.IsDefined(typeof(LeaderKind), data.leader), "The saved leader is unknown.");
                bonuses.SetLeader(data.leader);
            }

            RunSaveException.Require(data.boons != null && data.boons.Length <= RunRules.BOON_PICKS, "The saved boons are missing or too many.");
            foreach (BoonKind boon in data.boons)
            {
                RunSaveException.Require(BoonPicks.CanOffer(bonuses, boon) && Enum.IsDefined(typeof(BoonKind), boon), "The saved boons have one that is unknown, repeated or not allowed in its pick.");
                bonuses.AddBoon(boon);
            }

            return bonuses;
        }

        /// <summary>The leaders on offer: some exactly while the leader pick has no leader yet, all different.</summary>
        public static LeaderKind[] ReadLeaderOffers(RunSaveData data)
        {
            RunSaveException.Require(data.leaderOffers != null, "The save has no list of offered leaders.");
            bool isOpen = data.phase == RunPhase.LeaderPick && !data.hasLeader;
            RunSaveException.Require((data.leaderOffers.Length > 0) == isOpen && data.leaderOffers.Length <= RunRules.LEADER_OFFERS, "The saved leader offers do not fit the phase.");
            var seen = new HashSet<LeaderKind>();
            foreach (LeaderKind leader in data.leaderOffers)
            {
                RunSaveException.Require(Enum.IsDefined(typeof(LeaderKind), leader) && seen.Add(leader), "The saved leader offers have an unknown or repeated leader.");
            }

            bool followUpFits = data.phase != RunPhase.LeaderPick || !data.hasLeader || data.leader == LeaderKind.Captain || data.leader == LeaderKind.BannerBearer;
            RunSaveException.Require(followUpFits, "The saved leader pick waits for nothing.");
            return data.leaderOffers;
        }

        /// <summary>The Captain's units: some exactly while the leader pick waits for the Captain's unit, each one the catalog has.</summary>
        public static CatalogEntry[] ReadCaptainOffers(RunContent content, RunSaveData data)
        {
            RunSaveException.Require(data.captainOffers != null, "The save has no list of offered Captain's units.");
            bool isOpen = data.phase == RunPhase.LeaderPick && data.hasLeader && data.leader == LeaderKind.Captain;
            RunSaveException.Require((data.captainOffers.Length > 0) == isOpen && data.captainOffers.Length <= RunRules.ROTATION_CLASS_COUNT, "The saved Captain's units do not fit the phase.");
            var offers = new CatalogEntry[data.captainOffers.Length];
            for (int i = 0; i < offers.Length; i++)
            {
                offers[i] = content.Units.Find(data.captainOffers[i]);
                RunSaveException.Require(offers[i] != null, "A saved Captain's unit is not in the catalog: " + data.captainOffers[i] + ".");
                RunSaveException.Require(offers[i].IsInPool(RunRules.CURRENT_ACT), "A saved Captain's unit is not in the Act's pool: " + data.captainOffers[i] + ".");
            }

            return offers;
        }

        /// <summary>The open boon pick's cards: some exactly in the boon pick, all different and each one the pick may offer.</summary>
        public static BoonKind[] ReadBoonOffers(RunSaveData data, RunBonuses bonuses, DiceTray tray)
        {
            RunSaveException.Require(data.boonOffers != null, "The save has no list of offered boons.");
            bool isOpen = data.phase == RunPhase.BoonPick;
            RunSaveException.Require((data.boonOffers.Length > 0) == isOpen && data.boonOffers.Length <= RunRules.BOON_OFFERS, "The saved boon offers do not fit the phase.");
            RunSaveException.Require(isOpen || !data.boonRerollUsed, "The saved boon reroll is used outside a boon pick.");
            var seen = new HashSet<BoonKind>();
            foreach (BoonKind boon in data.boonOffers)
            {
                bool fits = Enum.IsDefined(typeof(BoonKind), boon) && seen.Add(boon) && BoonPicks.CanOffer(bonuses, tray, boon);
                RunSaveException.Require(fits, "The saved boon offers have a boon that is unknown, repeated or not allowed in this pick.");
            }

            return data.boonOffers;
        }

        /// <summary>Gilded Path's class picks still to make: only on the map with the boon taken, at most <see cref="RunRules.GILDED_PATH_FACES"/>.</summary>
        public static int ReadGildedPathLeft(RunSaveData data, RunBonuses bonuses)
        {
            int left = data.gildedPathLeft;
            bool inRange = left >= 0 && left <= RunRules.GILDED_PATH_FACES;
            bool fits = left == 0 || (data.phase == RunPhase.ChooseStop && bonuses.Has(BoonKind.GildedPath));
            RunSaveException.Require(inRange && fits, "The saved Gilded Path faces do not fit the run.");
            return left;
        }

        /// <summary>The choices made at the camp the player is on (Long Rest): only at a camp, all different, fewer than the camp gives.</summary>
        public static List<CampChoice> ReadCampChoices(RunSaveData data, RunBonuses bonuses)
        {
            RunSaveException.Require(data.campChoices != null, "The save has no list of camp choices.");
            bool fits = data.campChoices.Length == 0 || (data.phase == RunPhase.Camp && data.campChoices.Length < bonuses.CampChoices);
            RunSaveException.Require(fits, "The saved camp choices do not fit the phase.");
            var choices = new List<CampChoice>();
            foreach (CampChoice choice in data.campChoices)
            {
                RunSaveException.Require(Enum.IsDefined(typeof(CampChoice), choice) && !choices.Contains(choice), "The saved camp choices have one that is unknown or repeated.");
                choices.Add(choice);
            }

            return choices;
        }
    }
}
