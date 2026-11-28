namespace Autobattler.Run
{
    /// <summary>
    /// How a run recruits units: from the shop with gold, or by claiming faces of the Recruit dice for free. Shop must stay
    /// 0, so that a save from before the modes existed loads as a Shop run.
    /// </summary>
    public enum RunMode
    {
        Shop = 0,
        Dice = 1,
    }
}
