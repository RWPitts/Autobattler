using System;
using System.Collections.Generic;
using System.Linq;
using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>One option of an <see cref="EventAsset"/>: the text of its button and its effects (none, for a way to walk away).</summary>
    [Serializable]
    public sealed class EventChoiceEntry
    {
        [SerializeField, Tooltip("Text key of the choice's button in Text.csv.")]
        private string textKey;

        [SerializeField, Tooltip("What the choice does, all at once. Leave empty for a way to walk away.")]
        private List<EventEffectEntry> effects = new List<EventEffectEntry>();

        public string TextKey => textKey;

        public EventChoice ToChoice()
        {
            return new EventChoice(textKey, effects.Select(effect => effect.ToEffect()));
        }
    }
}
