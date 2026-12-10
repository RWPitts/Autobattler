using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// Gives every fight, elite and boss stop an enemy group from the pool of its floor (normal groups by stage, elite
    /// groups by the early or late pool, boss groups), avoiding the groups of the stops that link into it where the pool allows, and every
    /// event stop an event from the shuffled deck.
    /// </summary>
    internal static class StopContentAssigner
    {
        public static void Assign(MapBlueprint map, RunContent content, SeededRandom random, bool tutorial = false)
        {
            var deck = new EventDeck(content.Events, random);
            for (int floor = 1; floor <= map.FloorCount; floor++)
            {
                StopDraft[] stops = map.Floor(floor);
                for (int i = 0; i < stops.Length; i++)
                {
                    StopDraft stop = stops[i];
                    switch (stop.Type.Value)
                    {
                        case StopType.Fight:
                            stop.GroupId = tutorial && floor <= 2
                                ? OpeningTutorial.GroupForFloor(floor)
                                : Pick(content.Groups.NormalGroups(RunRules.StageOfFloor(floor)), LinkedGroupIds(map, floor, i), random);
                            break;
                        case StopType.Elite:
                            stop.GroupId = Pick(content.Groups.EliteGroups(RunRules.EliteStageOfFloor(floor)), LinkedGroupIds(map, floor, i), random);
                            break;
                        case StopType.Boss:
                            stop.GroupId = Pick(content.Groups.BossGroups(), LinkedGroupIds(map, floor, i), random);
                            break;
                        case StopType.Event:
                            stop.EventId = deck.Next();
                            break;
                    }
                }
            }
        }

        /// <summary>The groups of the stops of the floor before that link to this stop.</summary>
        private static HashSet<string> LinkedGroupIds(MapBlueprint map, int floor, int index)
        {
            var linked = new HashSet<string>();
            if (floor > 1)
            {
                foreach (StopDraft parent in map.Floor(floor - 1))
                {
                    if (parent.GroupId != null && parent.Links.Contains(index))
                    {
                        linked.Add(parent.GroupId);
                    }
                }
            }

            return linked;
        }

        private static string Pick(IReadOnlyList<EnemyGroup> pool, HashSet<string> avoid, SeededRandom random)
        {
            var candidates = new List<EnemyGroup>();
            foreach (EnemyGroup group in pool)
            {
                if (!avoid.Contains(group.Id))
                {
                    candidates.Add(group);
                }
            }

            if (candidates.Count == 0)
            {
                candidates.AddRange(pool);
            }

            return candidates[random.NextInt(candidates.Count)].Id;
        }
    }
}
