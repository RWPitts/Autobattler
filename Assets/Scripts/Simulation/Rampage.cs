namespace Autobattler.Simulation
{
    /// <summary>
    /// Rampage (Barbarian capstone): its basic attack also hits every other living enemy next to it, each as a real basic-attack hit
    /// for its attack damage (the same crit, no backstab): mana, Guard, Thorns and the on-hit passives act on each.
    /// </summary>
    internal static class Rampage
    {
        public static void HitNeighbours(BattleState state, PendingEffects pending, BattleUnit attacker, BattleUnit target, bool isCrit, bool halvesArmor)
        {
            if (!attacker.HasCapstone(ClassCapstone.Rampage))
            {
                return;
            }

            bool isTold = false;
            foreach (BattleUnit enemy in state.Units)
            {
                if (enemy != target && enemy.Team != attacker.Team && enemy.IsAlive && enemy.Hp > 0 && BattleGrid.Distance(attacker.Cell, enemy.Cell) <= 1)
                {
                    if (!isTold)
                    {
                        state.Emit(BattleEvent.CapstoneFired(state.Tick, attacker.Id, target.Id, ClassCapstone.Rampage));
                        isTold = true;
                    }

                    pending.AddDamage(attacker, enemy, attacker.AttackDamage, attacker.Definition.AttackDamageType, isCrit, isBasicAttack: true, halvesArmor: halvesArmor);
                }
            }
        }
    }
}
