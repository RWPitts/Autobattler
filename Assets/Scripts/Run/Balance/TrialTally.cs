namespace Autobattler.Run
{
    /// <summary>How many trials of one matchup the first team won, drew and lost.</summary>
    public readonly struct TrialTally
    {
        public TrialTally(int wins, int draws, int losses)
        {
            Wins = wins;
            Draws = draws;
            Losses = losses;
        }

        public int Wins { get; }
        public int Draws { get; }
        public int Losses { get; }

        /// <summary>True when the first team won a majority of the trials.</summary>
        public bool IsWon => Wins >= BalanceRules.WIN_TRIALS;

        public TrialTally Add(FightOutcome outcome)
        {
            switch (outcome)
            {
                case FightOutcome.Win:
                    return new TrialTally(Wins + 1, Draws, Losses);
                case FightOutcome.Loss:
                    return new TrialTally(Wins, Draws, Losses + 1);
                default:
                    return new TrialTally(Wins, Draws + 1, Losses);
            }
        }

        public override string ToString()
        {
            return Draws == 0 ? Wins + "-" + Losses : Wins + "-" + Losses + "-" + Draws;
        }
    }
}
