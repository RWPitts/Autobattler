using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>The run-level parts of a save (offers, and checks that a saved run fits the map and the content), apart from the map and the prep state, which read and write themselves.</summary>
    internal static class RunSaveCodec
    {
        private static readonly int[] VERSION_FOUR_XP_TO_NEXT = { 2, 6, 10, 20, 32 };

        public static RunSaveData MigrateToCurrentVersion(RunSaveData data)
        {
            if (data.version == RunRules.SAVE_VERSION)
            {
                return data;
            }

            RunSaveException.Require(data.version == RunRules.MIN_SUPPORTED_SAVE_VERSION, "The save has version " + data.version + ", not " + RunRules.SAVE_VERSION + ".");
            RunSaveException.Require(data.prep != null, "The save has no prep state.");
            PrepSaveData prep = CopyPrep(data.prep);
            MigrateVersionFourPartyProgress(prep);
            return CopyRun(data, prep);
        }

        private static PrepSaveData CopyPrep(PrepSaveData data)
        {
            return new PrepSaveData
            {
                gold = data.gold,
                randomState = data.randomState,
                partyLevel = data.partyLevel,
                partyXp = data.partyXp,
                classes = data.classes,
                shopCards = data.shopCards,
                shopFrozen = data.shopFrozen,
                units = data.units,
            };
        }

        private static RunSaveData CopyRun(RunSaveData data, PrepSaveData prep)
        {
            return new RunSaveData
            {
                version = RunRules.SAVE_VERSION,
                seed = data.seed,
                map = data.map,
                prep = prep,
                rewardRandomState = data.rewardRandomState,
                positionFloor = data.positionFloor,
                positionIndex = data.positionIndex,
                phase = data.phase,
                status = data.status,
                hearts = data.hearts,
                floorReached = data.floorReached,
                fightsWon = data.fightsWon,
                fightsLost = data.fightsLost,
                fightsDrawn = data.fightsDrawn,
                hadFallenStep = data.phase == RunPhase.Fallen ? data.fightsLost > 1 : data.fightsLost > 0,
                offers = data.offers,
                fallen = data.fallen,
            };
        }

        private static void MigrateVersionFourPartyProgress(PrepSaveData prep)
        {
            bool levelFits = prep.partyLevel >= 1 && prep.partyLevel <= RunRules.MAX_PARTY_LEVEL;
            RunSaveException.Require(levelFits, "The saved party level does not exist.");
            int oldXpToNext = prep.partyLevel == RunRules.MAX_PARTY_LEVEL ? 0 : VERSION_FOUR_XP_TO_NEXT[prep.partyLevel - 1];
            bool xpFits = prep.partyXp >= 0 && prep.partyXp < System.Math.Max(oldXpToNext, 1);
            RunSaveException.Require(xpFits, "The saved party XP does not fit its version 4 level.");

            int totalXp = prep.partyXp;
            for (int level = 1; level < prep.partyLevel; level++)
            {
                totalXp += VERSION_FOUR_XP_TO_NEXT[level - 1];
            }

            int currentLevel = 1;
            while (currentLevel < RunRules.MAX_PARTY_LEVEL && totalXp >= RunRules.XpToNext(currentLevel))
            {
                totalXp -= RunRules.XpToNext(currentLevel);
                currentLevel++;
            }

            prep.partyLevel = currentLevel;
            prep.partyXp = currentLevel == RunRules.MAX_PARTY_LEVEL ? 0 : totalXp;
        }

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

        public static FallenSaveData[] WriteFallen(IReadOnlyList<FallenUnit> fallen)
        {
            var saved = new FallenSaveData[fallen.Count];
            for (int i = 0; i < saved.Length; i++)
            {
                saved[i] = new FallenSaveData { unit = PrepSaveWriter.WriteUnit(fallen[i].Slot, fallen[i].Unit), choice = (int)fallen[i].Choice };
            }

            return saved;
        }

        /// <summary>Reads the units waiting on the Fallen step: board units with a known choice, none in a slot another unit holds, and there are some exactly when the phase is Fallen.</summary>
        public static List<FallenUnit> ReadFallen(RunContent content, RunSaveData data, Roster roster)
        {
            RunSaveException.Require(data.fallen != null, "The save has no list of fallen units.");
            RunSaveException.Require((data.fallen.Length > 0) == (data.phase == RunPhase.Fallen), "The saved fallen units do not fit the phase.");
            var fallen = new List<FallenUnit>();
            foreach (FallenSaveData saved in data.fallen)
            {
                RunSaveException.Require(saved != null, "A saved fallen unit is missing.");
                (Slot slot, OwnedUnit unit) = PrepSaveReader.ReadUnit(content.Units, saved.unit);
                RunSaveException.Require(!slot.IsBench, "A saved fallen unit does not come from the board.");
                RunSaveException.Require(Enum.IsDefined(typeof(FallenChoice), saved.choice), "A saved fallen unit has an unknown choice.");
                RunSaveException.Require(roster.Get(slot) == null, "A saved fallen unit's slot is taken.");
                foreach (FallenUnit other in fallen)
                {
                    RunSaveException.Require(!other.Slot.Equals(slot), "Two saved fallen units share a slot.");
                }

                fallen.Add(new FallenUnit(slot, unit, (FallenChoice)saved.choice));
            }

            return fallen;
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

        /// <summary>Checks the saved progress: status and phase agree, hearts and stats are possible, and the phase fits the stop the player is on.</summary>
        public static void CheckProgress(ActMap map, RunSaveData data)
        {
            RunSaveException.Require(Enum.IsDefined(typeof(RunPhase), data.phase) && Enum.IsDefined(typeof(RunStatus), data.status), "The save has an unknown phase or status.");
            RunSaveException.Require((data.status == RunStatus.InProgress) == (data.phase != RunPhase.Over), "The saved status and phase disagree.");
            RunSaveException.Require(data.hearts >= 0, "The saved hearts are negative.");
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
                case RunPhase.Fallen:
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
