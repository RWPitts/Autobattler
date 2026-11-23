using System;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>The run-level parts of a save (offers, and checks that a saved run fits the map and the content), apart from the map and the prep state, which read and write themselves.</summary>
    internal static class RunSaveCodec
    {
        public static OfferSaveData[] WriteOffers(UnitOffer[] offers)
        {
            var saved = new OfferSaveData[offers.Length];
            for (int i = 0; i < saved.Length; i++)
            {
                saved[i] = offers[i] == null
                    ? new OfferSaveData { unitId = string.Empty }
                    : new OfferSaveData { unitId = offers[i].Entry.Id, rank = offers[i].Rank, price = offers[i].Price };
            }

            return saved;
        }

        public static UnitOffer[] ReadOffers(RunContent content, RunSaveData data)
        {
            RunSaveException.Require(data.offers != null, "The save has no list of offers.");
            var offers = new UnitOffer[data.offers.Length];
            for (int i = 0; i < offers.Length; i++)
            {
                OfferSaveData saved = data.offers[i];
                RunSaveException.Require(saved != null, "A saved offer is missing.");
                if (string.IsNullOrEmpty(saved.unitId))
                {
                    continue;
                }

                CatalogEntry entry = content.Units.Find(saved.unitId);
                RunSaveException.Require(entry != null, "A saved offer is not in the catalog: " + saved.unitId + ".");
                RunSaveException.Require(saved.rank >= 1 && saved.rank <= SimulationRules.MAX_RANK && saved.price >= 0, "A saved offer has impossible numbers.");
                offers[i] = new UnitOffer(entry, saved.rank, saved.price);
            }

            return offers;
        }

        /// <summary>Checks that every enemy group and event the saved map names exists in the content.</summary>
        public static void CheckContent(ActMap map, RunContent content)
        {
            for (int floor = 1; floor <= map.FloorCount; floor++)
            {
                foreach (MapStop stop in map.Floor(floor))
                {
                    RunSaveException.Require(stop.GroupId == null || content.Groups.Find(stop.GroupId) != null, "The saved map uses an enemy group the content does not have: " + stop.GroupId + ".");
                    RunSaveException.Require(stop.EventId == null || content.Events.Find(stop.EventId) != null, "The saved map uses an event the content does not have: " + stop.EventId + ".");
                }
            }
        }

        /// <summary>Checks the saved progress: status and phase agree, lives and stats are possible, and the phase fits the stop the player is on.</summary>
        public static void CheckProgress(ActMap map, RunSaveData data)
        {
            RunSaveException.Require(Enum.IsDefined(typeof(RunPhase), data.phase) && Enum.IsDefined(typeof(RunStatus), data.status), "The save has an unknown phase or status.");
            RunSaveException.Require((data.status == RunStatus.InProgress) == (data.phase != RunPhase.Over), "The saved status and phase disagree.");
            RunSaveException.Require(data.lives >= 0 && data.lives <= RunRules.MAX_LIVES && (data.status == RunStatus.Lost) == (data.lives == 0), "The saved lives do not fit the status.");
            RunSaveException.Require(data.fightsWon >= 0 && data.fightsLost >= 0 && data.fightsDrawn >= 0, "A saved fight count is negative.");
            RunSaveException.Require(data.floorReached >= 0 && data.floorReached <= RunRules.BOSS_FLOOR, "The saved floor does not exist.");

            if (data.positionFloor == 0)
            {
                RunSaveException.Require(data.phase == RunPhase.ChooseStop || data.phase == RunPhase.Over, "The save has no position but is not choosing a stop.");
                return;
            }

            var position = new StopId(data.positionFloor, data.positionIndex);
            RunSaveException.Require(map.Contains(position) && data.floorReached >= position.Floor, "The saved position is not on the map.");
            RunSaveException.Require(PhaseFits(data.phase, map.Stop(position).Type), "The saved phase does not fit the stop the player is on.");
        }

        private static bool PhaseFits(RunPhase phase, StopType stop)
        {
            switch (phase)
            {
                case RunPhase.Prep:
                    return stop == StopType.Fight || stop == StopType.Elite || stop == StopType.Boss;
                case RunPhase.EliteReward:
                    return stop == StopType.Elite;
                case RunPhase.Merchant:
                    return stop == StopType.Merchant;
                case RunPhase.Event:
                    return stop == StopType.Event;
                case RunPhase.Camp:
                    return stop == StopType.Camp;
                default:
                    return true;
            }
        }
    }
}
