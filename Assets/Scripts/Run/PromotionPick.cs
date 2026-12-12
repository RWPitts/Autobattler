namespace Autobattler.Run
{
    /// <summary>
    /// The 4 promotion picks of a unit, made in this order: the branch (which of 2 versions of its move), the upgrade of
    /// that branch (the mastery or a second upgrade), one of its class's 2 capstones, and Ascension (another class's rule).
    /// None: no pick.
    /// </summary>
    public enum PromotionPick
    {
        None,
        Branch,
        Upgrade,
        Capstone,
        Ascension,
    }
}
