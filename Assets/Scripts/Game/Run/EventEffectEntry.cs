using System;
using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>One thing an event choice does, as it is written in an <see cref="EventAsset"/>.</summary>
    [Serializable]
    public sealed class EventEffectEntry
    {
        [SerializeField, Tooltip("What the effect does: change gold or lives, give XP, or give a random unit.")]
        private EventEffectKind kind;

        [SerializeField, Tooltip("Gold or lives (negative for a cost), the XP given, or the star level (1 to 3) of the random unit.")]
        private int amount;

        public EventEffectKind Kind => kind;
        public int Amount => amount;

        public EventEffect ToEffect()
        {
            switch (kind)
            {
                case EventEffectKind.Gold:
                    return EventEffect.Gold(amount);
                case EventEffectKind.Lives:
                    return EventEffect.Lives(amount);
                case EventEffectKind.Xp:
                    return EventEffect.Xp(amount);
                default:
                    return EventEffect.RandomUnit(amount);
            }
        }
    }
}
