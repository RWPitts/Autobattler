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

        /// <summary>Every entry above; the library must hold them all.</summary>
        public static readonly string[] Required = { STUN, ROOT, DEATH, RANK_UP, TRAIN, HEAL, HEART_BUFF, HEARTS };
    }
}
