namespace Autobattler.Simulation
{
    /// <summary>
    /// A stunned or frozen unit can't move, attack or cast. A rooted unit can't move. A hexed unit has half its armor
    /// and magic resist. A withered unit receives half healing (once with poison: never quartered). A hasted unit attacks
    /// faster (see <see cref="SimulationRules.HASTE_PERCENT"/>). Freeze is its own kind so playback can show ice instead of
    /// stars. A chilled unit attacks slower (Frostborn), a charmed one can't attack or cast but still moves (Feyborn), and a
    /// speed burst makes attacks and steps faster (Stormborn). A cursed unit takes more damage from hits (Warlock), and no enemy
    /// targets a stealthed one (Rogue); see <see cref="TraitRules"/>. A mana-blocked unit gains no mana, and a unit under Hold
    /// On can't drop below 1 HP (see <see cref="AbilityRider.HoldOn"/>). A taunted unit must target its taunter (see
    /// <see cref="Challenge"/>). The determinism hash stores the number: add new values at the end only.
    /// </summary>
    public enum StatusKind
    {
        Stun,
        Root,
        Freeze,
        Hex,
        Wither,
        Haste,
        Chill,
        Charm,
        SpeedBurst,
        Curse,
        Stealth,
        ManaBlock,
        HoldOn,
        Taunt
    }
}
