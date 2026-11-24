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

        /// <summary>A unit is healed, in a fight or a Wounded unit on the prep screen.</summary>
        public const string HEAL = "heal";

        /// <summary>The hearts that float up when a Wounded unit is healed.</summary>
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

        /// <summary>Every entry above; the library must hold them all.</summary>
        public static readonly string[] Required = { STUN, ROOT, DEATH, RANK_UP, TRAIN, HEAL, HEART_BUFF, HEARTS, SHIELD_ON, SHIELD_OFF, GUARD, DEATH_WARD, THORNS, RAGE };
    }
}
