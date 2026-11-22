using System;
using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>
    /// The Act map: 13 floors of 3 or 4 stops and the boss floor (14) with one stop. Every stop links to 1 or 2 stops of
    /// the next floor. It is made once from the run seed (<see cref="ActMapGenerator"/>) and never changes.
    /// </summary>
    public sealed class ActMap
    {
        private readonly MapStop[][] floors;

        internal ActMap(MapStop[][] floors)
        {
            this.floors = floors;
        }

        /// <summary>The number of floors, the boss floor included (14).</summary>
        public int FloorCount => floors.Length;

        /// <summary>The stops of a floor (1 to 14), left to right.</summary>
        public IReadOnlyList<MapStop> Floor(int floor)
        {
            return floors[floor - 1];
        }

        public MapStop Stop(StopId id)
        {
            return floors[id.Floor - 1][id.Index];
        }

        /// <summary>Whether a stop with this id exists on the map.</summary>
        public bool Contains(StopId id)
        {
            return id.Floor >= 1 && id.Floor <= floors.Length && id.Index >= 0 && id.Index < floors[id.Floor - 1].Length;
        }

        public MapStop Boss => floors[floors.Length - 1][0];

        internal MapSaveData ToSave()
        {
            var stops = new List<StopSaveData>();
            foreach (MapStop[] floor in floors)
            {
                foreach (MapStop stop in floor)
                {
                    var links = new int[stop.Links.Count];
                    for (int i = 0; i < links.Length; i++)
                    {
                        links[i] = stop.Links[i].Index;
                    }

                    stops.Add(new StopSaveData
                    {
                        floor = stop.Id.Floor,
                        index = stop.Id.Index,
                        type = stop.Type,
                        groupId = stop.GroupId,
                        eventId = stop.EventId,
                        links = links,
                    });
                }
            }

            return new MapSaveData { stops = stops.ToArray() };
        }

        /// <summary>Rebuilds a map from a save, refusing one that does not have the shape the rules give a map.</summary>
        internal static ActMap FromSave(MapSaveData data)
        {
            RunSaveException.Require(data != null && data.stops != null, "The save has no map.");
            List<List<StopSaveData>> saved = GroupByFloor(data.stops);
            RunSaveException.Require(saved.Count == RunRules.BOSS_FLOOR, "The saved map does not have " + RunRules.BOSS_FLOOR + " floors.");

            var floors = new MapStop[saved.Count][];
            for (int f = 0; f < saved.Count; f++)
            {
                int nextSize = f + 1 < saved.Count ? saved[f + 1].Count : 0;
                bool isBossFloor = f + 1 == RunRules.BOSS_FLOOR;
                RunSaveException.Require(
                    isBossFloor ? saved[f].Count == 1 : saved[f].Count >= RunRules.MIN_STOPS_PER_FLOOR && saved[f].Count <= RunRules.MAX_STOPS_PER_FLOOR,
                    "Floor " + (f + 1) + " of the saved map has the wrong number of stops.");
                floors[f] = new MapStop[saved[f].Count];
                for (int i = 0; i < saved[f].Count; i++)
                {
                    floors[f][i] = ToStop(saved[f][i], nextSize);
                }
            }

            return new ActMap(floors);
        }

        private static List<List<StopSaveData>> GroupByFloor(StopSaveData[] stops)
        {
            var saved = new List<List<StopSaveData>>();
            foreach (StopSaveData stop in stops)
            {
                RunSaveException.Require(stop != null && stop.links != null, "A stop of the saved map is missing.");
                if (stop.floor == saved.Count + 1)
                {
                    saved.Add(new List<StopSaveData>());
                }

                RunSaveException.Require(
                    saved.Count > 0 && stop.floor == saved.Count && stop.index == saved[saved.Count - 1].Count,
                    "The stops of the saved map are out of order.");
                saved[saved.Count - 1].Add(stop);
            }

            return saved;
        }

        private static MapStop ToStop(StopSaveData stop, int nextFloorSize)
        {
            RunSaveException.Require(Enum.IsDefined(typeof(StopType), stop.type), "A saved stop has an unknown type.");
            bool hasEnemy = stop.type == StopType.Fight || stop.type == StopType.Elite || stop.type == StopType.Boss;
            RunSaveException.Require(
                hasEnemy == !string.IsNullOrEmpty(stop.groupId) && (stop.type == StopType.Event) == !string.IsNullOrEmpty(stop.eventId),
                "A saved stop has the wrong enemy group or event.");

            bool isBossFloor = nextFloorSize == 0;
            RunSaveException.Require(
                isBossFloor ? stop.links.Length == 0 : stop.links.Length >= 1 && stop.links.Length <= RunRules.MAX_LINKS_PER_STOP,
                "A saved stop has the wrong number of links.");
            var links = new StopId[stop.links.Length];
            for (int i = 0; i < links.Length; i++)
            {
                RunSaveException.Require(stop.links[i] >= 0 && stop.links[i] < nextFloorSize, "A saved stop links to a stop that does not exist.");
                links[i] = new StopId(stop.floor + 1, stop.links[i]);
            }

            return new MapStop(new StopId(stop.floor, stop.index), stop.type, NoneIfEmpty(stop.groupId), NoneIfEmpty(stop.eventId), links);
        }

        /// <summary>Unity's JSON writes a missing string as an empty one, so an empty id in a save means none.</summary>
        private static string NoneIfEmpty(string id)
        {
            return string.IsNullOrEmpty(id) ? null : id;
        }
    }
}
