namespace Autobattler.Run
{
    /// <summary>
    /// The 3 promotion picks of a unit, made in this order: the branch (which of 2 versions of its move), the upgrade of
    /// that branch (the mastery or a second upgrade), and one of its class's 2 capstones. None: no pick.
    /// </summary>
    public enum PromotionPick
    {
        None,
        Branch,
        Upgrade,
        Capstone,
    }
}
