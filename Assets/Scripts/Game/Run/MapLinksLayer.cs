using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>One straight link drawn on the map: where it runs, how it looks and how much of it is drawn (0 to 1, from its start).</summary>
    public readonly struct MapLine
    {
        public MapLine(Vector2 from, Vector2 to, Color color, float width, float fill = 1f)
        {
            From = from;
            To = to;
            Color = color;
            Width = width;
            Fill = fill;
        }

        public Vector2 From { get; }
        public Vector2 To { get; }
        public Color Color { get; }
        public float Width { get; }
        public float Fill { get; }
    }

    /// <summary>A see-through layer that draws the map's links as lines (<see cref="Painter2D"/>) under the stops.</summary>
    public sealed class MapLinksLayer : VisualElement
    {
        private readonly List<MapLine> lines = new List<MapLine>();

        public MapLinksLayer()
        {
            AddToClassList("map-links");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        /// <summary>Replaces the lines drawn and repaints.</summary>
        public void SetLines(IEnumerable<MapLine> newLines)
        {
            lines.Clear();
            lines.AddRange(newLines);
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            painter.lineCap = LineCap.Round;
            foreach (MapLine line in lines)
            {
                painter.lineWidth = line.Width;
                painter.strokeColor = line.Color;
                painter.BeginPath();
                painter.MoveTo(line.From);
                painter.LineTo(Vector2.Lerp(line.From, line.To, Mathf.Clamp01(line.Fill)));
                painter.Stroke();
            }
        }
    }
}
