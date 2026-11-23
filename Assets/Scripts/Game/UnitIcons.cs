using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>Draws a unit's shape and rank badge on UI elements: the shop cards, bench slots, inspector and drag ghost.</summary>
    public static class UnitIcons
    {
        private const string BADGE_CLASS = "rank-badge";

        public static void ShowShape(VisualElement icon, Sprite sprite, Color tint)
        {
            icon.style.backgroundImage = new StyleBackground(sprite);
            icon.style.unityBackgroundImageTintColor = tint;
        }

        public static void ClearShape(VisualElement icon)
        {
            icon.style.backgroundImage = StyleKeyword.None;
        }

        /// <summary>Shows a round badge with the rank number inside the holder, or nothing for a rank of 0; the holder needs no other children.</summary>
        public static void ShowRank(VisualElement holder, int rank)
        {
            if (rank <= 0)
            {
                holder.Clear();
                return;
            }

            if (holder.childCount == 0)
            {
                var badge = new Label { pickingMode = PickingMode.Ignore };
                badge.AddToClassList(BADGE_CLASS);
                holder.Add(badge);
            }

            ((Label)holder[0]).text = rank.ToString();
        }

        /// <summary>The badge shown by <see cref="ShowRank"/> in a holder, or null when there is none.</summary>
        public static VisualElement RankBadge(VisualElement holder)
        {
            return holder.childCount > 0 ? holder[0] : null;
        }
    }
}
