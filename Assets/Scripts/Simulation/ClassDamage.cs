namespace Autobattler.Simulation
{
    /// <summary>
    /// The class rules' and upgrades' changes to a hit's base damage, before crit and mitigation: Ranger distance, Barbarian crowds (dealt and
    /// taken), Curse, the Hollow (4) veil below half HP and the Bloodlust capstone. Each is a percent of the base damage, and they add up. Poison, burns,
    /// Thorns and a Mirrorblade's splash are not hits and never come here.
    /// </summary>
    internal static class ClassDamage
    {
        public static int Adjust(BattleState state, BattleUnit source, BattleUnit victim, int baseDamage)
        {
            if (source.Team == victim.Team)
            {
                return baseDamage;
            }

            int percent = 100 + RangerAim.BonusPercent(state, source, victim) + BarbarianFury.DealtPercent(state, source)
                - BarbarianFury.TakenPercent(state, victim) - HollowRites.TakenPercent(state, victim) + WarlockCurse.TakenPercent(state, victim) + Bloodlust.DealtPercent(source);
            return baseDamage * percent / 100;
        }
    }
}
