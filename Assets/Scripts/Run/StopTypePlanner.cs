using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// Decides what every stop is. Floors 1 to 3 are fights, floor 13 is camps and floor 14 the boss. Elites go on single
    /// stops of floors 4 to 12 (see <see cref="ElitePlacer"/>), then 1 or 2 blacksmiths on other stops of those floors (see
    /// <see cref="BlacksmithPlacer"/>). Every other stop is a fight, event, merchant (from floor 5) or camp by weight.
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

            ElitePlacer.Place(map, random);
            BlacksmithPlacer.Place(map, random);
            for (int floor = RunRules.FIGHT_ONLY_FLOORS + 1; floor < RunRules.CAMP_FLOOR; floor++)
            {
                foreach (StopDraft stop in map.Floor(floor))
                {
                    stop.Type ??= RollFreeType(floor, random);
                }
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

        private static void SetFloor(StopDraft[] floor, StopType type)
        {
            foreach (StopDraft stop in floor)
            {
                stop.Type = type;
            }
        }
    }
}
