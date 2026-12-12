using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>A small hover box with a name and a line, placed beside what the pointer is over (a top bar icon, a die).</summary>
    public sealed class HoverBox
    {
        private const float GAP = 8f;
        private const string WIDE_CLASS = "picks-hover--wide";

        private readonly VisualElement box;
        private readonly Label nameLabel;
        private readonly Label lineLabel;

        /// <param name="box">The box (absolute, in the same document) with the labels picks-hover-name and picks-hover-line.</param>
        public HoverBox(VisualElement box)
        {
            this.box = box;
            nameLabel = box.Q<Label>("picks-hover-name");
            lineLabel = box.Q<Label>("picks-hover-line");
            box.pickingMode = PickingMode.Ignore;
        }

        /// <summary>Shows the box under a panel rect, from its left edge.</summary>
        public void ShowBelow(string name, string line, Rect area)
        {
            Vector2 topLeft = box.parent.WorldToLocal(new Vector2(area.xMin, area.yMax + GAP));
            box.style.left = topLeft.x;
            box.style.right = StyleKeyword.Null;
            box.style.top = topLeft.y;
            box.style.bottom = StyleKeyword.Null;
            box.RemoveFromClassList(WIDE_CLASS);
            Show(name, line);
        }

        /// <summary>Shows the box over a panel rect, from its left edge.</summary>
        public void ShowAbove(string name, string line, Rect area)
        {
            Vector2 bottomLeft = box.parent.WorldToLocal(new Vector2(area.xMin, area.yMin - GAP));
            box.style.left = bottomLeft.x;
            box.style.right = StyleKeyword.Null;
            box.style.top = StyleKeyword.Auto;
            box.style.bottom = box.parent.layout.height - bottomLeft.y;
            box.RemoveFromClassList(WIDE_CLASS);
            Show(name, line);
        }

        /// <summary>Shows the box, wider for a list of options, to the left of a panel rect (a card at the screen's right), its top at the panel height <paramref name="top"/>.</summary>
        public void ShowLeftOf(string name, string line, Rect area, float top, float gap)
        {
            Vector2 topRight = box.parent.WorldToLocal(new Vector2(area.xMin - gap, top));
            box.style.left = StyleKeyword.Auto;
            box.style.right = box.parent.layout.width - topRight.x;
            box.style.top = topRight.y;
            box.style.bottom = StyleKeyword.Null;
            box.AddToClassList(WIDE_CLASS);
            Show(name, line);
        }

        public void Hide()
        {
            box.style.display = DisplayStyle.None;
        }

        private void Show(string name, string line)
        {
            nameLabel.text = name;
            lineLabel.text = line;
            box.style.display = DisplayStyle.Flex;
        }
    }
}
