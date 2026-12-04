using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>Turns a simulated fight into the run's outcome (team A is the player): only team A winning is a win; a draw (both sides down on the same tick, or the safety cap) is a loss.</summary>
    public static class FightOutcomes
    {
        public static FightOutcome Of(BattleResult result)
        {
            return result.Winner == BattleWinner.TeamA ? FightOutcome.Win : FightOutcome.Loss;
        }
    }
}
