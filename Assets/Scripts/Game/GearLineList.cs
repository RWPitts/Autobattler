using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// Fills a holder with a piece's lines, one label each; a line that fires only once a fight on its wearer is followed by
    /// that tag, and a line that does nothing on its wearer is greyed and followed by the reason.
    /// </summary>
    public static class GearLineList
    {
        private const string LINE_CLASS = "gear-line";
        private const string NO_EFFECT_CLASS = "gear-line--no-effect";
        private const string REASON_CLASS = "gear-line__reason";
        private const string TAG_CLASS = "gear-line__tag";

        public static void Fill(VisualElement holder, IEnumerable<GearLine> lines)
        {
            holder.Clear();
            foreach (GearLine line in lines)
            {
                Label label = AddLabel(holder, line.Text, LINE_CLASS);
                if (line.IsOnceAFight)
                {
                    AddLabel(holder, GearText.OnceAFightTag(), TAG_CLASS);
                }

                if (line.HasEffect)
                {
                    continue;
                }

                label.AddToClassList(NO_EFFECT_CLASS);
                AddLabel(holder, GearText.NoEffectLine(line.NoEffect), REASON_CLASS);
            }
        }

        private static Label AddLabel(VisualElement holder, string text, string styleClass)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(styleClass);
            holder.Add(label);
            return label;
        }
    }
}
