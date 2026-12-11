using Autobattler.Simulation;

namespace Autobattler
{
    /// <summary>
    /// How playback shows each capstone acting. A big capstone gets its whole tell every time it acts; a frequent one
    /// (it acts on most hits or ticks) gets a small glint every time, and its callout and sound only now and then.
    /// </summary>
    public static class CapstoneTells
    {
        /// <summary>True for the capstones that act often: Eagle Eye, Bloodlust, Rampage, Curse Link, Assassin's Edge and Hallowed Ground.</summary>
        public static bool IsFrequent(ClassCapstone capstone)
        {
            switch (capstone)
            {
                case ClassCapstone.EagleEye:
                case ClassCapstone.Bloodlust:
                case ClassCapstone.Rampage:
                case ClassCapstone.CurseLink:
                case ClassCapstone.AssassinsEdge:
                case ClassCapstone.HallowedGround:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>True for the capstones whose tell also freezes the fight for a moment: Last Stand and Martyrdom.</summary>
        public static bool StopsTime(ClassCapstone capstone)
        {
            return capstone == ClassCapstone.LastStand || capstone == ClassCapstone.Martyrdom;
        }

        /// <summary>True for the capstones whose tell waits for the hit it explains to land: Last Stand and Assassin's Edge.</summary>
        public static bool WaitsForHit(ClassCapstone capstone)
        {
            return capstone == ClassCapstone.LastStand || capstone == ClassCapstone.AssassinsEdge;
        }
    }
}
