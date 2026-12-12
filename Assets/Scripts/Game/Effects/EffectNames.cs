namespace Autobattler
{
    /// <summary>The library entries the game asks for by itself, not through a unit's <see cref="UnitEffects"/>: statuses, events and the run's hearts.</summary>
    public static class EffectNames
    {
        /// <summary>Loops over the head of a stunned unit.</summary>
        public const string STUN = "stun";

        /// <summary>Loops at the feet of a rooted unit.</summary>
        public const string ROOT = "root";

        /// <summary>A unit dies.</summary>
        public const string DEATH = "death";

        /// <summary>A unit ranks up.</summary>
        public const string RANK_UP = "rank_up";

        /// <summary>A unit is trained.</summary>
        public const string TRAIN = "train";

        /// <summary>A unit is healed in a fight.</summary>
        public const string HEAL = "heal";

        /// <summary>The hearts that float up where a heal ability lands (a unit's ability impact).</summary>
        public const string HEART_BUFF = "heart_buff";

        /// <summary>Hearts are gained or a fallen unit is brought back.</summary>
        public const string HEARTS = "hearts";

        /// <summary>A shield is given to a unit.</summary>
        public const string SHIELD_ON = "shield_on";

        /// <summary>A shield fades or is used up.</summary>
        public const string SHIELD_OFF = "shield_off";

        /// <summary>A Guard steps in and takes half of a hit meant for the ally behind it.</summary>
        public const string GUARD = "guard";

        /// <summary>A Death Ward keeps a unit from falling.</summary>
        public const string DEATH_WARD = "death_ward";

        /// <summary>Thorns hurt a melee attacker.</summary>
        public const string THORNS = "thorns";

        /// <summary>Loops over a raging unit while its rage lasts.</summary>
        public const string RAGE = "rage";

        /// <summary>Loops over a frozen unit while the freeze lasts.</summary>
        public const string FREEZE = "freeze";

        /// <summary>The frost that bursts out of a Frostcaller as its Rime Burst goes off.</summary>
        public const string RIME_BURST = "rime_burst";

        /// <summary>Loops over a hexed unit while the hex lasts.</summary>
        public const string HEX = "hex";

        /// <summary>A puff of poison on a unit each time its poison pulses.</summary>
        public const string POISON_PULSE = "poison_pulse";

        /// <summary>The flash of a Deadeye's double damage on a wounded target.</summary>
        public const string EXECUTE = "execute";

        /// <summary>The dust a Raider kicks up at each step of its charge, and where it lands.</summary>
        public const string DASH_DUST = "smoke_puff";

        /// <summary>A treant grows out of the ground.</summary>
        public const string TREANT_GROW = "treant_grow";

        /// <summary>The flash of coins where a Cutpurse lands a killing blow.</summary>
        public const string COIN_FLASH = "coin_flash";

        /// <summary>A gold flash on a unit whose big capstone acts.</summary>
        public const string CAPSTONE = "capstone";

        /// <summary>A red ring that loops at the feet of a taunted unit while the taunt lasts.</summary>
        public const string TAUNT = "taunt";

        /// <summary>The impact where a Snares trap snaps shut on the unit that stepped on it.</summary>
        public const string TRAP_SNAP = "hit_impact";

        /// <summary>Loops on the ground of a burning cell (the Fireball family's second effect), under the units standing there.</summary>
        public const string CELL_FIRE = "cell_fire";

        /// <summary>Loops under <see cref="CELL_FIRE"/>: a ring pulled toward the colour of the team whose fire it is.</summary>
        public const string CELL_FIRE_EDGE = "cell_fire_edge";

        /// <summary>A small flame that loops on a Burning unit while the burn lasts.</summary>
        public const string BURNING = "burning";

        /// <summary>The flash where a cleanse frees a unit of a stun, root, freeze or poison.</summary>
        public const string CLEANSE = "cleanse";

        /// <summary>A wind streak that loops behind a Marauder while its Cleave speed lasts.</summary>
        public const string CLEAVE_WIND = "cleave_wind";

        /// <summary>Not a library entry: as a unit's ability projectile it means no projectile at all (empty keeps the arrow).</summary>
        public const string NO_PROJECTILE = "none";

        /// <summary>Every library entry above; the library must hold them all.</summary>
        public static readonly string[] Required = { STUN, ROOT, DEATH, RANK_UP, TRAIN, HEAL, HEART_BUFF, HEARTS, SHIELD_ON, SHIELD_OFF, GUARD, DEATH_WARD, THORNS, RAGE, FREEZE, RIME_BURST, HEX, POISON_PULSE, EXECUTE, DASH_DUST, TREANT_GROW, COIN_FLASH, CAPSTONE, TAUNT, TRAP_SNAP, CELL_FIRE, CELL_FIRE_EDGE, BURNING, CLEANSE, CLEAVE_WIND };
    }
}
