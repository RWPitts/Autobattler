using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// Decides what every stop is. Floors 1 to 3 are fights, floor 13 is camps and floor 14 the boss. Elites fall on two
    /// "gate" floors (every stop an elite, one from floors 6-8 and one from floors 10-12) and sometimes a third floor
    /// where only some stops are elites, so every path meets 2 or 3 of them whatever route it takes. Every other stop is
    /// a fight, event, merchant (from floor 5) or camp by weight.
    /// </summary>
    internal static class StopTypePlanner
    {
        public static void Assign(MapBlueprint map, SeededRandom random)
        {
            SetFloor(map.Floor(RunRules.BOSS_FLOOR), StopType.Boss);
            SetFloor(map.Floor(RunRules.CAMP_FLOOR), StopType.Camp);
            for (int floor = 1; floor <= RunRules.FIGHT_ONLY_FLOORS; floor++)
            {
                SetFloor(map.Floor(floor), StopType.Fight);
            }

            PlaceElites(map, random);
            for (int floor = RunRules.FIGHT_ONLY_FLOORS + 1; floor < RunRules.CAMP_FLOOR; floor++)
            {
                foreach (StopDraft stop in map.Floor(floor))
                {
                    stop.Type ??= RollFreeType(floor, random);
                }
            }
        }

        private static void PlaceElites(MapBlueprint map, SeededRandom random)
        {
            int firstGate = Between(RunRules.FIRST_GATE_MIN_FLOOR, RunRules.FIRST_GATE_MAX_FLOOR, random);
            int secondGate = Between(RunRules.SECOND_GATE_MIN_FLOOR, RunRules.SECOND_GATE_MAX_FLOOR, random);
            SetFloor(map.Floor(firstGate), StopType.Elite);
            SetFloor(map.Floor(secondGate), StopType.Elite);

            if (random.NextInt(RunRules.PERCENT) < RunRules.PARTIAL_ELITE_FLOOR_PERCENT)
            {
                int partial = PartialFloor(firstGate, secondGate, random);
                MakeSomeElite(map.Floor(partial), random);
            }
        }

        /// <summary>A floor from the first elite floor to the one before the camps that is not a gate floor and not next to one.</summary>
        private static int PartialFloor(int firstGate, int secondGate, SeededRandom random)
        {
            var candidates = new List<int>();
            for (int floor = RunRules.ELITE_FIRST_FLOOR; floor < RunRules.CAMP_FLOOR; floor++)
            {
                if (System.Math.Abs(floor - firstGate) > 1 && System.Math.Abs(floor - secondGate) > 1)
                {
                    candidates.Add(floor);
                }
            }

            return candidates[random.NextInt(candidates.Count)];
        }

        /// <summary>Makes at least one and at most all but one stop of the floor an elite, so a path can pass it by.</summary>
        private static void MakeSomeElite(StopDraft[] floor, SeededRandom random)
        {
            int count = 1 + random.NextInt(floor.Length - 1);
            var open = new List<StopDraft>(floor);
            for (int i = 0; i < count; i++)
            {
                int pick = random.NextInt(open.Count);
                open[pick].Type = StopType.Elite;
                open.RemoveAt(pick);
            }
        }

        private static StopType RollFreeType(int floor, SeededRandom random)
        {
            int merchantWeight = floor >= RunRules.MERCHANT_FIRST_FLOOR ? RunRules.MERCHANT_WEIGHT : 0;
            int roll = random.NextInt(RunRules.FIGHT_WEIGHT + RunRules.EVENT_WEIGHT + merchantWeight + RunRules.CAMP_WEIGHT);
            roll -= RunRules.FIGHT_WEIGHT;
            if (roll < 0)
            {
                return StopType.Fight;
            }

            roll -= RunRules.EVENT_WEIGHT;
            if (roll < 0)
            {
                return StopType.Event;
            }

            roll -= merchantWeight;
            return roll < 0 ? StopType.Merchant : StopType.Camp;
        }

        private static int Between(int min, int max, SeededRandom random)
        {
            return min + random.NextInt(max - min + 1);
        }

        private static void SetFloor(StopDraft[] floor, StopType type)
        {
            foreach (StopDraft stop in floor)
            {
                stop.Type = type;
            }
        }
    }
}
