using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>One stop while the map is being made: its links, type and content are filled in step by step.</summary>
    internal sealed class StopDraft
    {
        public StopType? Type;
        public string GroupId;
        public string EventId;
        public readonly List<int> Links = new List<int>();
    }

    /// <summary>A map under construction: a floor size each, then links, types and content added by the generator's steps.</summary>
    internal sealed class MapBlueprint
    {
        private readonly StopDraft[][] floors = new StopDraft[RunRules.BOSS_FLOOR][];

        /// <summary>Gives each of the 13 floors 3 or 4 stops and the boss floor one.</summary>
        public MapBlueprint(SeededRandom random)
        {
            for (int floor = 1; floor <= RunRules.ACT_FLOORS; floor++)
            {
                int size = RunRules.MIN_STOPS_PER_FLOOR + random.NextInt(RunRules.MAX_STOPS_PER_FLOOR - RunRules.MIN_STOPS_PER_FLOOR + 1);
                floors[floor - 1] = NewFloor(size);
            }

            floors[RunRules.BOSS_FLOOR - 1] = NewFloor(1);
        }

        public int FloorCount => floors.Length;

        public StopDraft[] Floor(int floor)
        {
            return floors[floor - 1];
        }

        public ActMap ToMap()
        {
            var made = new MapStop[floors.Length][];
            for (int f = 0; f < floors.Length; f++)
            {
                made[f] = new MapStop[floors[f].Length];
                for (int i = 0; i < floors[f].Length; i++)
                {
                    StopDraft draft = floors[f][i];
                    var links = new StopId[draft.Links.Count];
                    for (int l = 0; l < links.Length; l++)
                    {
                        links[l] = new StopId(f + 2, draft.Links[l]);
                    }

                    made[f][i] = new MapStop(new StopId(f + 1, i), draft.Type.Value, draft.GroupId, draft.EventId, links);
                }
            }

            return new ActMap(made);
        }

        private static StopDraft[] NewFloor(int size)
        {
            var floor = new StopDraft[size];
            for (int i = 0; i < size; i++)
            {
                floor[i] = new StopDraft();
            }

            return floor;
        }
    }
}
