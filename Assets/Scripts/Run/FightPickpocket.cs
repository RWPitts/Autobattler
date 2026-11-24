using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>The gold the player's Cutpurses stole in a fight. Only team A (the player) is paid: an enemy Cutpurse's steals are for show.</summary>
    public static class FightPickpocket
    {
        public static int GoldOf(BattleResult result)
        {
            int gold = 0;
            foreach (BattleEvent battleEvent in result.Events)
            {
                if (battleEvent.Type == BattleEventType.Pickpocketed && result.Units[battleEvent.UnitId].Team == Team.TeamA)
                {
                    gold += battleEvent.Amount;
                }
            }

            return gold;
        }
    }
}
