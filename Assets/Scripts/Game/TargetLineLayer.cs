using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// A see-through layer over the whole screen that draws first-target lines: a dot at the unit, a line, and an
    /// arrowhead at its target. It takes no clicks. Positions are panel points, the same space as a cell's rectangle.
    /// </summary>
    public sealed class TargetLineLayer : VisualElement
    {
        private readonly TargetLineSettings settings;
        private readonly List<DrawnLine> lines = new List<DrawnLine>();

        public TargetLineLayer(TargetLineSettings settings)
        {
            this.settings = settings;
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = style.top = style.right = style.bottom = 0f;
            generateVisualContent += Draw;
        }

        /// <summary>Removes every line.</summary>
        public void Clear()
        {
            if (lines.Count == 0)
            {
                return;
            }

            lines.Clear();
            MarkDirtyRepaint();
        }

        /// <summary>Replaces the lines with this one set. Each is shifted sideways (see <see cref="TargetLineSpread"/>) so lines never lie on top of each other.</summary>
        public void SetLines(IReadOnlyList<(Rect start, Rect end, Color color)> newLines)
        {
            var centers = new List<(Vector2 start, Vector2 end)>();
            foreach ((Rect start, Rect end, Color color) in newLines)
            {
                centers.Add((start.center, end.center));
            }

            float[] offsets = TargetLineSpread.Offsets(centers, settings.SideOffset, settings.StackSpread);
            lines.Clear();
            for (int i = 0; i < newLines.Count; i++)
            {
                lines.Add(new DrawnLine(newLines[i].start, newLines[i].end, newLines[i].color, offsets[i]));
            }

            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            foreach (DrawnLine line in lines)
            {
                DrawLine(painter, line);
            }
        }

        private void DrawLine(Painter2D painter, DrawnLine line)
        {
            Vector2 direction = line.To.center - line.From.center;
            float distance = direction.magnitude;
            if (distance < 1f)
            {
                return;
            }

            direction /= distance;
            float cellSize = Mathf.Min(line.From.width, line.From.height);
            Vector2 side = TargetLineSpread.LeftOf(direction) * line.Offset;
            Vector2 start = line.From.center + direction * (cellSize * settings.StartGap) + side;
            Vector2 tip = line.To.center - direction * (cellSize * settings.EndGap) + side;
            if (Vector2.Dot(tip - start, direction) <= settings.ArrowSize)
            {
                return;
            }

            Color color = line.Color;
            color.a = settings.Alpha;
            Vector2 arrowBase = tip - direction * settings.ArrowSize;
            Vector2 wing = new Vector2(-direction.y, direction.x) * (settings.ArrowSize * 0.5f);

            painter.strokeColor = color;
            painter.lineWidth = settings.LineWidth;
            painter.lineCap = LineCap.Butt;
            painter.BeginPath();
            painter.MoveTo(start);
            painter.LineTo(arrowBase);
            painter.Stroke();

            painter.fillColor = color;
            painter.BeginPath();
            painter.MoveTo(tip);
            painter.LineTo(arrowBase + wing);
            painter.LineTo(arrowBase - wing);
            painter.ClosePath();
            painter.Fill();

            painter.BeginPath();
            painter.Arc(start, settings.DotRadius, Angle.Degrees(0f), Angle.Degrees(360f));
            painter.ClosePath();
            painter.Fill();
        }

        private readonly struct DrawnLine
        {
            public DrawnLine(Rect start, Rect end, Color color, float offset)
            {
                From = start;
                To = end;
                Color = color;
                Offset = offset;
            }

            public Rect From { get; }
            public Rect To { get; }
            public Color Color { get; }

            /// <summary>How far the line is shifted to the left of the way it points, in pixels.</summary>
            public float Offset { get; }
        }
    }
}
