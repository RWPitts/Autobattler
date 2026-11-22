using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>Turns a simulated fight into the run's outcome (team A is the player).</summary>
    public static class FightOutcomes
    {
        public static FightOutcome Of(BattleResult result)
        {
            switch (result.Winner)
            {
                case BattleWinner.TeamA:
                    return FightOutcome.Win;
                case BattleWinner.TeamB:
                    return FightOutcome.Loss;
                default:
                    return FightOutcome.Draw;
            }
        }
    }
}
