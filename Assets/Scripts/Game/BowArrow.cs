using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Finds the arrow a bow unit holds. The character maker's prefabs carry every weapon, with only the unit's own
    /// active: the holder <c>HandRight/Bow</c> is always active, its <c>Bow</c> and <c>Arrow</c> only on bow units.
    /// </summary>
    public static class BowArrow
    {
        private const string HAND_NAME = "HandRight";
        private const string BOW_NAME = "Bow";
        private const string ARROW_NAME = "Arrow";

        /// <summary>The renderer of the active arrow in <paramref name="character"/>'s right hand, or null when it holds no bow.</summary>
        public static SpriteRenderer Find(Transform character)
        {
            Transform hand = FindDeep(character, HAND_NAME);
            Transform bowHolder = hand != null ? hand.Find(BOW_NAME) : null;
            Transform arrow = bowHolder != null ? bowHolder.Find(ARROW_NAME) : null;
            if (arrow == null || !arrow.gameObject.activeInHierarchy)
            {
                return null;
            }

            SpriteRenderer arrowRenderer = arrow != null ? arrow.GetComponentInChildren<SpriteRenderer>(true) : null;
            return arrowRenderer != null && arrowRenderer.sprite != null ? arrowRenderer : null;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name)
            {
                return root;
            }

            foreach (Transform child in root)
            {
                Transform found = FindDeep(child, name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
