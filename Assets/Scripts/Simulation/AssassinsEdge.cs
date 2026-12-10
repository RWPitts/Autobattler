namespace Autobattler.Simulation
{
    /// <summary>
    /// Assassin's Edge (Rogue capstone): the Rogue's hits (its basic attacks and its move) skip Guard and the victim's shield, which
    /// stays untouched, and an enemy they bring to 0 HP can't be saved: no Hold On, Death Ward, Undying Rage or Last Stand. Poison
    /// and burn pulses are not hits and follow the normal rules (see <see cref="PendingEffects"/>).
    /// </summary>
    internal static class AssassinsEdge
    {
        public static bool Has(BattleUnit source)
        {
            return source != null && source.Capstone == ClassCapstone.AssassinsEdge;
        }
    }
}
