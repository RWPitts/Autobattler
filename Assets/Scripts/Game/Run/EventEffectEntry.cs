using System;
using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>One thing an event choice does, as it is written in an <see cref="EventAsset"/>.</summary>
    [Serializable]
    public sealed class EventEffectEntry
    {
        [SerializeField, Tooltip("What the effect does: change gold or hearts, give XP, give a random unit, give a random normal piece of gear, or give an earned die face (to the spare faces).")]
        private EventEffectKind kind;

        [SerializeField, Tooltip("Gold or hearts (negative for a cost), the XP given, the rank (1 to 9) of the random unit, or for a face its kind: 2 Wild, 5 Echo, 7 Big Training. Unused for gear.")]
        private int amount;

        public EventEffectKind Kind => kind;
        public int Amount => amount;

        public EventEffect ToEffect()
        {
            switch (kind)
            {
                case EventEffectKind.Gold:
                    return EventEffect.Gold(amount);
                case EventEffectKind.Hearts:
                    return EventEffect.Hearts(amount);
                case EventEffectKind.Xp:
                    return EventEffect.Xp(amount);
                case EventEffectKind.RandomGear:
                    return EventEffect.RandomGear();
                case EventEffectKind.Face:
                    return EventEffect.Face((FaceKind)amount);
                default:
                    return EventEffect.RandomUnit(amount);
            }
        }
    }
}
