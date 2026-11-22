using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>Draws a unit's shape and star pips on UI elements: the shop cards, bench slots, inspector and drag ghost.</summary>
    public static class UnitIcons
    {
        private const string PIP_CLASS = "star-pip";

        public static void ShowShape(VisualElement icon, Sprite sprite, Color tint)
        {
            icon.style.backgroundImage = new StyleBackground(sprite);
            icon.style.unityBackgroundImageTintColor = tint;
        }

        public static void ClearShape(VisualElement icon)
        {
            icon.style.backgroundImage = StyleKeyword.None;
        }

        /// <summary>Shows <paramref name="stars"/> pips in a row; the container needs no other children.</summary>
        public static void ShowStars(VisualElement pips, int stars)
        {
            if (pips.childCount == stars)
            {
                return;
            }

            pips.Clear();
            for (int i = 0; i < stars; i++)
            {
                var pip = new VisualElement { pickingMode = PickingMode.Ignore };
                pip.AddToClassList(PIP_CLASS);
                pips.Add(pip);
            }
        }
    }
}
