using System;
using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The class band across the top of a unit card or bench slot: puts the class--&lt;class&gt; USS class on the element,
    /// and Prep.uss colours the band from it (the colours are the --class-* variables in Theme.uss).
    /// </summary>
    public static class ClassBand
    {
        private static readonly string[] styleClasses = BuildStyleClasses();

        /// <summary>Shows a unit's class on a card or slot, or no class (null).</summary>
        public static void Show(VisualElement card, UnitClass? unitClass)
        {
            for (int i = 0; i < styleClasses.Length; i++)
            {
                card.EnableInClassList(styleClasses[i], unitClass.HasValue && (int)unitClass.Value == i);
            }
        }

        /// <summary>Gives a copy of a card the same class band as the card.</summary>
        public static void Copy(VisualElement from, VisualElement to)
        {
            foreach (string styleClass in styleClasses)
            {
                to.EnableInClassList(styleClass, from.ClassListContains(styleClass));
            }
        }

        private static string[] BuildStyleClasses()
        {
            var classes = (UnitClass[])Enum.GetValues(typeof(UnitClass));
            var names = new string[classes.Length];
            foreach (UnitClass unitClass in classes)
            {
                names[(int)unitClass] = "class--" + unitClass.ToString().ToLowerInvariant();
            }

            return names;
        }
    }
}
