using Autobattler.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The box under the traits strip that explains the origin chip under the pointer: its name and count, the board
    /// units that count, and each breakpoint's effect (lit when reached, grey with "Out of reach this run" when the run
    /// can't). It sits under its chip, kept within the strip's width.
    /// </summary>
    public sealed class TraitHoverBox
    {
        private const string LINE_CLASS = "trait-hover__line";
        private const string LINE_REACHED_CLASS = "trait-hover__line--reached";
        private const string LINE_OUT_CLASS = "trait-hover__line--out";
        private const string OUT_NOTE_CLASS = "trait-hover__out";

        private readonly VisualElement box;
        private readonly VisualElement layer;
        private readonly VisualElement strip;
        private readonly Label nameLabel;
        private readonly Label countingLabel;
        private readonly VisualElement lines;

        public TraitHoverBox(VisualElement root)
        {
            layer = root;
            strip = root.Q("traits-panel");
            box = root.Q("trait-hover");
            nameLabel = box.Q<Label>("trait-hover-name");
            countingLabel = box.Q<Label>("trait-hover-counting");
            lines = box.Q("trait-hover-lines");
            Hide();
        }

        /// <summary>The origin shown, or null while the box is hidden.</summary>
        public UnitOrigin? Shown { get; private set; }

        /// <summary>Shows an origin under <paramref name="row"/> (its chip on the strip).</summary>
        public void Show(TraitRow data, VisualElement row)
        {
            Shown = data.Origin;
            nameLabel.text = GameText.Format("trait.hover_title", TraitText.NameOf(data.Origin), data.Count);
            countingLabel.text = GameText.Format("trait.counting", UnitNames(data));
            lines.Clear();
            for (int i = 0; i < data.States.Count; i++)
            {
                AddLine(data.Origin, i, data.States[i]);
            }

            Rect chip = row.worldBound;
            Rect area = strip.worldBound;
            float left = Mathf.Clamp(chip.x, area.xMin, Mathf.Max(area.xMin, area.xMax - box.resolvedStyle.width));
            box.style.left = left - layer.worldBound.x;
            box.style.top = chip.yMax - layer.worldBound.y;
            box.style.visibility = Visibility.Visible;
        }

        /// <summary>Hides the box; it keeps its layout, so its width is known when it is next placed.</summary>
        public void Hide()
        {
            Shown = null;
            box.style.visibility = Visibility.Hidden;
        }

        private void AddLine(UnitOrigin origin, int index, BreakpointState state)
        {
            string effect = GameText.Format("trait.breakpoint_line", TraitList.BreakpointOf(index), TraitText.BreakpointLine(origin, index));
            var line = new Label(effect) { pickingMode = PickingMode.Ignore };
            line.AddToClassList(LINE_CLASS);
            line.EnableInClassList(LINE_REACHED_CLASS, state == BreakpointState.Reached);
            line.EnableInClassList(LINE_OUT_CLASS, state == BreakpointState.OutOfReach);
            lines.Add(line);
            if (state == BreakpointState.OutOfReach)
            {
                var note = new Label(GameText.Get("trait.out_of_reach")) { pickingMode = PickingMode.Ignore };
                note.AddToClassList(OUT_NOTE_CLASS);
                lines.Add(note);
            }
        }

        private static string UnitNames(TraitRow data)
        {
            string names = string.Empty;
            for (int i = 0; i < data.UnitNameKeys.Count; i++)
            {
                string name = GameText.Get(data.UnitNameKeys[i]);
                names = i == 0 ? name : GameText.Format("trait.name_join", names, name);
            }

            return names;
        }
    }
}
