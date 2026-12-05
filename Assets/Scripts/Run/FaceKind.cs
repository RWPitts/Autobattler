namespace Autobattler.Run
{
    /// <summary>What a Recruit die face shows. Class faces are the plain kind; the rest are special faces that take a class face's place.</summary>
    public enum FaceKind
    {
        /// <summary>A unit of the face's class.</summary>
        Class,

        /// <summary>A unit of the face's class, one tier higher (never past the top tier).</summary>
        Gilded,

        /// <summary>Takes the class of the other dice when it lands, after them, and shows a unit of that class.</summary>
        Wild,

        /// <summary>A coin pile: gold when claimed.</summary>
        Gold,

        /// <summary>A crate: a random normal piece of gear when claimed.</summary>
        Gear,

        /// <summary>A copy of the unit type of a random unit the player owns, at the recruit rank.</summary>
        Echo,
    }
}
