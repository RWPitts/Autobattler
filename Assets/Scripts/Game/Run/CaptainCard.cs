using System;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>One unit the Captain offers: its portrait at its rank, name, class and tier, and its move in one line. Pressing it takes the unit.</summary>
    public sealed class CaptainCard
    {
        private readonly Button button;
        private readonly VisualElement portrait;
        private readonly VisualElement rank;
        private readonly Label name;
        private readonly Label classLine;
        private readonly Label move;

        public CaptainCard(Action clicked)
        {
            button = new Button();
            button.AddToClassList("pick-card");
            button.AddToClassList("captain-card");
            button.clicked += clicked;
            var band = new VisualElement { pickingMode = PickingMode.Ignore };
            band.AddToClassList("class-band");
            button.Add(band);
            portrait = new VisualElement { pickingMode = PickingMode.Ignore };
            portrait.AddToClassList("captain-portrait");
            button.Add(portrait);
            rank = new VisualElement { pickingMode = PickingMode.Ignore };
            rank.AddToClassList("rank-holder");
            portrait.Add(rank);
            name = Text("pick-card-name");
            classLine = Text("captain-class");
            move = Text("pick-card-line");
        }

        public Button Element => button;

        /// <summary>The unit's portrait, where its flight to the top bar starts.</summary>
        public VisualElement Portrait => portrait;

        public Sprite Sprite { get; private set; }
        public Color Tint { get; private set; }

        public void Show(CatalogEntry unit, UnitAsset asset, Color teamColor)
        {
            Sprite = asset.PortraitSprite;
            Tint = asset.IconTint(teamColor);
            UnitIcons.ShowShape(portrait, Sprite, Tint);
            UnitIcons.ShowRank(rank, RunRules.CAPTAIN_UNIT_RANK);
            ClassBand.Show(button, unit.Class);
            name.text = GameText.Get(asset.NameKey);
            classLine.text = GameText.Format("leader.captain_class", ClassText.NameOf(unit.Class), unit.Tier);
            move.text = AbilitySummary.Build(asset.ToDefinition(), RunRules.CAPTAIN_UNIT_RANK, GameText.Get);
            button.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            button.style.display = DisplayStyle.None;
        }

        private Label Text(string styleClass)
        {
            var label = new Label { pickingMode = PickingMode.Ignore };
            label.AddToClassList(styleClass);
            button.Add(label);
            return label;
        }
    }
}
