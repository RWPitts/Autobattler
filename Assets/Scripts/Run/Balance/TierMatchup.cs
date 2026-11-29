namespace Autobattler.Run
{
    /// <summary>One labelled matchup and what the first side did in it.</summary>
    public sealed class TierMatchup
    {
        public TierMatchup(string label, TrialTally tally)
        {
            Label = label;
            Tally = tally;
        }

        public string Label { get; }
        public TrialTally Tally { get; }
    }
}
