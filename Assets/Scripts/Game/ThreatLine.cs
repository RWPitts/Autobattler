using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>The prep screen's note beside the enemy team: what the enemy group is built to do (a label and a line), hidden when it has no threat.</summary>
    internal sealed class ThreatLine
    {
        private readonly VisualElement box;
        private readonly Label nameLabel;
        private readonly Label lineLabel;

        public ThreatLine(VisualElement root)
        {
            box = root.Q("threat-box");
            nameLabel = root.Q<Label>("threat-name");
            lineLabel = root.Q<Label>("threat-line");
        }

        public void Show(EnemyThreat? threat)
        {
            box.style.display = threat.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            if (threat.HasValue)
            {
                nameLabel.text = ThreatText.TitleOf(threat.Value);
                lineLabel.text = ThreatText.LineOf(threat.Value);
            }
        }
    }
}
