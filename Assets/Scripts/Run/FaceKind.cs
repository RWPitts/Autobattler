namespace Autobattler.Run
{
    /// <summary>
    /// What a Recruit die face shows. A new die has Class faces and one basic face (Gold, Gear or Training); Gilded, Wild,
    /// Echo and Big Training are earned. The numbers are saved, so new kinds go at the end.
    /// </summary>
    public enum FaceKind
    {
        /// <summary>A unit of the face's class.</summary>
        Class,

        /// <summary>A unit of the face's class, claimed with <see cref="RunRules.GILDED_BONUS_LEVELS"/> bonus levels.</summary>
        Gilded,

        /// <summary>Takes the class of the other dice when it lands, after them, and shows a unit of that class.</summary>
        Wild,

        /// <summary>A coin pile: gold when claimed.</summary>
        Gold,

        /// <summary>A crate: a random normal piece of gear when claimed.</summary>
        Gear,

        /// <summary>A copy of the unit type of a random unit the player owns, at the recruit rank.</summary>
        Echo,

        /// <summary>A scroll: dragged onto a unit the player owns, it trains that unit for the Training XP.</summary>
        Training,

        /// <summary>A golden scroll: trains like <see cref="Training"/> for twice the XP, and pairs with it.</summary>
        BigTraining,
    }
}
