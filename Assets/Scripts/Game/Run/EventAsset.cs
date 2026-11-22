using System.Collections.Generic;
using System.Linq;
using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>A map event as an asset: its title and story text keys and its 2 or 3 choices. <see cref="ToDefinition"/> makes the run rules' plain <see cref="EventDefinition"/>.</summary>
    [CreateAssetMenu(fileName = "Event", menuName = "Autobattler/Run/Event")]
    public sealed class EventAsset : ScriptableObject
    {
        [SerializeField, Tooltip("Unique id of the event. The map and a saved run store it, so a save only loads while the id stays the same.")]
        private string id;

        [SerializeField, Tooltip("Text key of the event's title in Text.csv.")]
        private string titleKey;

        [SerializeField, Tooltip("Text key of the event's story text in Text.csv.")]
        private string textKey;

        [SerializeField, Tooltip("The 2 or 3 options the player picks from.")]
        private List<EventChoiceEntry> choices = new List<EventChoiceEntry>();

        public string Id => id;

        public EventDefinition ToDefinition()
        {
            return new EventDefinition(id, titleKey, textKey, choices.Select(choice => choice.ToChoice()));
        }
    }
}
