using System;
using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>A map event: its title and story text keys and its 2 or 3 choices. Plain data; the game layer builds it from an asset.</summary>
    public sealed class EventDefinition
    {
        private readonly EventChoice[] choices;

        public EventDefinition(string id, string titleKey, string textKey, IEnumerable<EventChoice> choices)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("An event needs an id.", nameof(id));
            }

            this.choices = new List<EventChoice>(choices).ToArray();
            if (this.choices.Length < RunRules.MIN_EVENT_CHOICES || this.choices.Length > RunRules.MAX_EVENT_CHOICES)
            {
                throw new ArgumentException("An event has " + RunRules.MIN_EVENT_CHOICES + " or " + RunRules.MAX_EVENT_CHOICES + " choices.", nameof(choices));
            }

            Id = id;
            TitleKey = titleKey;
            TextKey = textKey;
        }

        public string Id { get; }
        public string TitleKey { get; }
        public string TextKey { get; }
        public IReadOnlyList<EventChoice> Choices => choices;
    }
}
