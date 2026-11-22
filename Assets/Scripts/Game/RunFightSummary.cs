namespace Autobattler
{
    /// <summary>What a fight of a run did, for the result screen: the gold it paid and the lives before and after.</summary>
    public readonly struct RunFightSummary
    {
        public RunFightSummary(int goldGained, int livesBefore, int livesAfter)
        {
            GoldGained = goldGained;
            LivesBefore = livesBefore;
            LivesAfter = livesAfter;
        }

        public int GoldGained { get; }
        public int LivesBefore { get; }
        public int LivesAfter { get; }
    }
}
