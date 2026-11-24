namespace Autobattler.Run
{
    /// <summary>
    /// What an enemy group is built to do to a player's board. A group has exactly one, and the previews name it, so a
    /// player can read the fight before it starts and change the formation or the army to meet it.
    /// </summary>
    public enum EnemyThreat
    {
        /// <summary>Leapers and backstabbers reach the units in the back row.</summary>
        DivesBackLine,

        /// <summary>Area damage that hurts units standing next to each other.</summary>
        PunishesBunched,

        /// <summary>High armor: physical damage barely scratches it, so it needs magic damage.</summary>
        Armored,

        /// <summary>High magic resist: magic damage barely scratches it, so it needs physical damage.</summary>
        Warded,

        /// <summary>Healers keep the group alive, so damage has to burst through their healing.</summary>
        Sustains,

        /// <summary>Raiders charge down an edge lane and hit whatever stands there or behind it: an open edge suffers. New values go at the end: group assets store the number.</summary>
        FlanksEdge
    }
}
