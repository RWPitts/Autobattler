using System;
using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>One option of an event: the text key of its button and what it does (nothing, for a way to walk away).</summary>
    public sealed class EventChoice
    {
        private readonly EventEffect[] effects;

        public EventChoice(string textKey, IEnumerable<EventEffect> effects)
        {
            if (string.IsNullOrEmpty(textKey))
            {
                throw new ArgumentException("An event choice needs a text key.", nameof(textKey));
            }

            this.effects = new List<EventEffect>(effects).ToArray();
            foreach (EventEffect effect in this.effects)
            {
                switch (effect.Kind)
                {
                    case EventEffectKind.Gold:
                        GoldChange += effect.Amount;
                        break;
                    case EventEffectKind.Hearts:
                        HeartsChange += effect.Amount;
                        break;
                    case EventEffectKind.RandomUnit:
                        if (UnitRank != 0)
                        {
                            throw new ArgumentException("A choice gives at most one unit.", nameof(effects));
                        }

                        UnitRank = effect.Amount;
                        break;
                    case EventEffectKind.Xp:
                        throw new ArgumentException("No event gives XP until steps 5o and 6 design it.", nameof(effects));
                    case EventEffectKind.RandomGear:
                        GearCount++;
                        break;
                    case EventEffectKind.Face:
                        if (Face.HasValue)
                        {
                            throw new ArgumentException("A choice gives at most one face.", nameof(effects));
                        }

                        Face = effect.FaceKind;
                        break;
                }
            }

            TextKey = textKey;
        }

        public string TextKey { get; }
        public IReadOnlyList<EventEffect> Effects => effects;

        /// <summary>The total gold change of the choice (negative when it costs gold).</summary>
        public int GoldChange { get; }

        /// <summary>The total hearts change of the choice (negative when it costs hearts).</summary>
        public int HeartsChange { get; }

        /// <summary>The rank of the random unit the choice gives, or 0 when it gives none.</summary>
        public int UnitRank { get; }

        /// <summary>How many random normal pieces of gear the choice gives.</summary>
        public int GearCount { get; }

        /// <summary>The special face the choice gives, placed before the choice's other effects apply; null when it gives none.</summary>
        public FaceKind? Face { get; }
    }
}
