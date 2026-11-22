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
                    case EventEffectKind.Lives:
                        LivesChange += effect.Amount;
                        break;
                    case EventEffectKind.RandomUnit:
                        if (UnitStar != 0)
                        {
                            throw new ArgumentException("A choice gives at most one unit.", nameof(effects));
                        }

                        UnitStar = effect.Amount;
                        break;
                }
            }

            TextKey = textKey;
        }

        public string TextKey { get; }
        public IReadOnlyList<EventEffect> Effects => effects;

        /// <summary>The total gold change of the choice (negative when it costs gold).</summary>
        public int GoldChange { get; }

        /// <summary>The total lives change of the choice.</summary>
        public int LivesChange { get; }

        /// <summary>The star level of the random unit the choice gives, or 0 when it gives none.</summary>
        public int UnitStar { get; }
    }
}
