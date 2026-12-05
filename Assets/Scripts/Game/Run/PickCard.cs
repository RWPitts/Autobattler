using System;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>One card of a leader or boon pick: its picture, name and line. Pressing it picks it.</summary>
    public sealed class PickCard
    {
        private readonly Button button;
        private readonly VisualElement art;
        private readonly Label name;
        private readonly Label line;
        private string artClass;

        public PickCard(Action clicked)
        {
            button = new Button();
            button.AddToClassList("pick-card");
            button.clicked += clicked;
            art = new VisualElement { pickingMode = PickingMode.Ignore };
            art.AddToClassList("pick-art");
            art.AddToClassList("pick-card-art");
            button.Add(art);
            name = new Label { pickingMode = PickingMode.Ignore };
            name.AddToClassList("pick-card-name");
            button.Add(name);
            line = new Label { pickingMode = PickingMode.Ignore };
            line.AddToClassList("pick-card-line");
            button.Add(line);
        }

        public Button Element => button;

        /// <summary>The card's picture, where the pick's flight to the top bar starts.</summary>
        public VisualElement Art => art;

        /// <summary>The style class of the picture shown (the leader's portrait or the boon's icon).</summary>
        public string ArtClass => artClass;

        public void Show(string pictureClass, string nameText, string lineText)
        {
            if (artClass != null)
            {
                art.RemoveFromClassList(artClass);
            }

            artClass = pictureClass;
            art.AddToClassList(artClass);
            name.text = nameText;
            line.text = lineText;
            button.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            button.style.display = DisplayStyle.None;
        }
    }
}
