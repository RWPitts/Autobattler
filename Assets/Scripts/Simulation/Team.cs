namespace Autobattler.Simulation
{
    /// <summary>The two sides. Team A owns rows 0-2 and fights toward higher rows; team B owns rows 3-5.</summary>
    public enum Team
    {
        TeamA,
        TeamB
    }

    /// <summary>How a fight ended.</summary>
    public enum BattleWinner
    {
        TeamA,
        TeamB,
        Draw
    }
}
