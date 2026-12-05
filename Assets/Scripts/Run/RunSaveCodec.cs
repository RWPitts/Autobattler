using System;
using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>The run-level parts of a save (offers, the path walked, and checks that a saved run fits the map and the content), apart from the map and the prep state, which read and write themselves.</summary>
    internal static class RunSaveCodec
    {
        public static OfferSaveData[] WriteOffers(GearOffer[] offers)
        {
            var saved = new OfferSaveData[offers.Length];
            for (int i = 0; i < saved.Length; i++)
            {
                saved[i] = offers[i] == null
                    ? new OfferSaveData { gearId = string.Empty }
                    : new OfferSaveData { gearId = offers[i].Piece.Id, masterwork = offers[i].Piece.Masterwork, price = offers[i].Price };
            }

            return saved;
        }

        public static GearOffer[] ReadOffers(RunContent content, RunSaveData data)
        {
            RunSaveException.Require(data.offers != null, "The save has no list of offers.");
            var offers = new GearOffer[data.offers.Length];
            for (int i = 0; i < offers.Length; i++)
            {
                OfferSaveData saved = data.offers[i];
                RunSaveException.Require(saved != null, "A saved offer is missing.");
                if (string.IsNullOrEmpty(saved.gearId))
                {
                    continue;
                }

                GearCatalogEntry entry = content.Gear.Find(new OwnedGear(saved.gearId, saved.masterwork));
                RunSaveException.Require(entry != null, "A saved offer is not in the gear catalog: " + saved.gearId + ".");
                RunSaveException.Require(saved.price >= 0, "A saved offer has an impossible price.");
                offers[i] = new GearOffer(entry, saved.price);
            }

            return offers;
        }

        public static FaceOfferSaveData[] WriteFaceOffers(FaceOffer[] offers)
        {
            return Array.ConvertAll(offers, offer => offer == null
                ? new FaceOfferSaveData { taken = true }
                : new FaceOfferSaveData { kind = offer.Kind, price = offer.Price });
        }

        public static FaceOffer[] ReadFaceOffers(RunSaveData data)
        {
            RunSaveException.Require(data.faceOffers != null, "The save has no list of face offers.");
            var offers = new FaceOffer[data.faceOffers.Length];
            for (int i = 0; i < offers.Length; i++)
            {
                FaceOfferSaveData saved = data.faceOffers[i];
                RunSaveException.Require(saved != null, "A saved face offer is missing.");
                if (saved.taken)
                {
                    continue;
                }

                bool special = saved.kind != FaceKind.Class && Enum.IsDefined(typeof(FaceKind), saved.kind);
                RunSaveException.Require(special && saved.price >= 0, "A saved face offer has an unknown kind or an impossible price.");
                offers[i] = new FaceOffer(saved.kind, saved.price);
            }

            return offers;
        }

        /// <summary>The open face placement: a face offer still on offer at an elite reward or the merchant, or an event choice that gives a face.</summary>
        public static int? ReadFacePlacement(RunSaveData data, FaceOffer[] faceOffers, EventDefinition current)
        {
            if (!data.facePlacementOpen)
            {
                return null;
            }

            int index = data.facePlacementIndex;
            bool fits = data.phase == RunPhase.Event
                ? current != null && index >= 0 && index < current.Choices.Count && current.Choices[index].Face.HasValue
                : (data.phase == RunPhase.EliteReward || data.phase == RunPhase.Merchant) && index >= 0 && index < faceOffers.Length && faceOffers[index] != null;
            RunSaveException.Require(fits, "The saved face placement does not fit the stop's cards or choices.");
            return index;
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
        public static List<FallenUnit> ReadFallen(RunContent content, RunSaveData data, Roster roster, RunBonuses bonuses)
        {
            RunSaveException.Require(data.fallen != null, "The save has no list of fallen units.");
            RunSaveException.Require((data.fallen.Length > 0) == (data.phase == RunPhase.Fallen), "The saved fallen units do not fit the phase.");
            var fallen = new List<FallenUnit>();
            foreach (FallenSaveData saved in data.fallen)
            {
                RunSaveException.Require(saved != null, "A saved fallen unit is missing.");
                (Slot slot, OwnedUnit unit) = PrepSaveReader.ReadUnit(content.Units, content.Gear, bonuses, saved.unit);
                RunSaveException.Require(!slot.IsBench, "A saved fallen unit does not come from the board.");
                RunSaveException.Require(Enum.IsDefined(typeof(FallenChoice), saved.choice), "A saved fallen unit has an unknown choice.");
                RunSaveException.Require(roster.Get(slot) == null, "A saved fallen unit's slot is taken.");
                foreach (FallenUnit other in fallen)
                {
                    RunSaveException.Require(!other.Slot.Equals(slot), "Two saved fallen units share a slot.");
                }

                fallen.Add(new FallenUnit(slot, unit, bonuses.HeartCost(unit.Rank), (FallenChoice)saved.choice));
            }

            return fallen;
        }

        public static int[] WritePathFloors(IReadOnlyList<StopId> path)
        {
            var floors = new int[path.Count];
            for (int i = 0; i < floors.Length; i++)
            {
                floors[i] = path[i].Floor;
            }

            return floors;
        }

        public static int[] WritePathIndices(IReadOnlyList<StopId> path)
        {
            var indices = new int[path.Count];
            for (int i = 0; i < indices.Length; i++)
            {
                indices[i] = path[i].Index;
            }

            return indices;
        }

        /// <summary>Reads the stops walked: it starts on floor 1, each step is linked from the one before, and it ends on the saved position (empty before the first move).</summary>
        public static List<StopId> ReadPath(ActMap map, RunSaveData data)
        {
            RunSaveException.Require(data.pathFloors != null && data.pathIndices != null, "The save has no path.");
            RunSaveException.Require(data.pathFloors.Length == data.pathIndices.Length, "The saved path's floors and stops do not match.");
            bool hasPosition = data.positionFloor != 0;
            RunSaveException.Require(hasPosition == (data.pathFloors.Length > 0), "The saved path does not fit the position.");

            var path = new List<StopId>();
            for (int i = 0; i < data.pathFloors.Length; i++)
            {
                var step = new StopId(data.pathFloors[i], data.pathIndices[i]);
                RunSaveException.Require(map.Contains(step), "A step of the saved path is not on the map.");
                if (i == 0)
                {
                    RunSaveException.Require(step.Floor == 1, "The saved path does not start on floor 1.");
                }
                else
                {
                    RunSaveException.Require(IsLinked(map, path[i - 1], step), "A step of the saved path is not linked from the one before it.");
                }

                path.Add(step);
            }

            if (hasPosition)
            {
                RunSaveException.Require(path[path.Count - 1] == new StopId(data.positionFloor, data.positionIndex), "The saved path does not end on the position.");
            }

            return path;
        }

        private static bool IsLinked(ActMap map, StopId from, StopId to)
        {
            foreach (StopId link in map.Stop(from).Links)
            {
                if (link == to)
                {
                    return true;
                }
            }

            return false;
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
            RunSaveException.Require(data.fightsWon >= 0 && data.fightsLost >= 0, "A saved fight count is negative.");
            RunSaveException.Require(data.floorReached >= 0 && data.floorReached <= RunRules.BOSS_FLOOR, "The saved floor does not exist.");

            if (data.positionFloor == 0)
            {
                bool fitsStart = data.phase == RunPhase.LeaderPick || data.phase == RunPhase.ChooseStop || data.phase == RunPhase.Over;
                RunSaveException.Require(fitsStart, "The save has no position but is not picking a leader or choosing a stop.");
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
                case RunPhase.Blacksmith:
                    return stop == StopType.Blacksmith;
                case RunPhase.LeaderPick:
                    return false;
                default:
                    return true;
            }
        }
    }
}
