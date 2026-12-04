using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>How a map road is drawn, from the player's point of view.</summary>
    public enum MapRoadLook
    {
        /// <summary>Left behind and not taken: a faded road with faint specks.</summary>
        Behind,

        /// <summary>Still ahead: a full dirt road with worn specks.</summary>
        Ahead,

        /// <summary>A road the player can take now: gold dashes.</summary>
        Open,

        /// <summary>The player's own path: a solid gold line.</summary>
        Path,
    }

    /// <summary>A road to draw: its curve, its look and how much of its pattern is drawn (0 to 1 of its length, from its start).</summary>
    public readonly struct DrawnRoad
    {
        public DrawnRoad(MapRoad road, MapRoadLook look, float fill = 1f)
        {
            Road = road;
            Look = look;
            Fill = fill;
        }

        public MapRoad Road { get; }
        public MapRoadLook Look { get; }
        public float Fill { get; }
    }

    /// <summary>
    /// A see-through layer under the stops that draws the map's roads with <see cref="Painter2D"/>: a grass edge and a dirt bed
    /// under every road, then each road's look on top (specks, dashes or the gold path), the player's path last.
    /// </summary>
    public sealed class MapRoadsLayer : VisualElement
    {
        private static readonly MapRoadLook[] PATTERN_ORDER = { MapRoadLook.Behind, MapRoadLook.Ahead, MapRoadLook.Open, MapRoadLook.Path };

        private readonly MapSettings settings;
        private readonly List<DrawnRoad> roads = new List<DrawnRoad>();
        private readonly List<Vector2> piece = new List<Vector2>();

        public MapRoadsLayer(MapSettings settings)
        {
            this.settings = settings;
            AddToClassList("map-roads");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        /// <summary>Replaces the roads drawn and repaints.</summary>
        public void SetRoads(IEnumerable<DrawnRoad> newRoads)
        {
            roads.Clear();
            roads.AddRange(newRoads);
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            painter.lineCap = LineCap.Round;
            painter.lineJoin = LineJoin.Round;
            foreach (DrawnRoad road in roads)
            {
                StrokeLine(painter, road.Road.Points, road.Look == MapRoadLook.Behind ? settings.BehindRoadDirt : settings.RoadDirt);
            }

            foreach (DrawnRoad road in roads)
            {
                StrokeLine(painter, road.Road.Points, road.Look == MapRoadLook.Behind ? settings.BehindRoadBed : settings.RoadBed);
            }

            foreach (MapRoadLook look in PATTERN_ORDER)
            {
                DrawPattern(painter, look);
            }
        }

        private void DrawPattern(Painter2D painter, MapRoadLook look)
        {
            switch (look)
            {
                case MapRoadLook.Behind:
                    DrawDots(painter, look, settings.BehindDots);
                    break;
                case MapRoadLook.Ahead:
                    DrawDots(painter, look, settings.AheadDots);
                    break;
                case MapRoadLook.Open:
                    DrawDashes(painter, settings.OpenInk);
                    DrawDashes(painter, settings.OpenGold);
                    break;
                case MapRoadLook.Path:
                    DrawPath(painter, settings.PathInk);
                    DrawPath(painter, settings.PathGold);
                    DrawPath(painter, settings.PathShine);
                    break;
            }
        }

        private void DrawDots(Painter2D painter, MapRoadLook look, RoadDots dots)
        {
            painter.fillColor = dots.Color;
            foreach (DrawnRoad road in roads)
            {
                if (road.Look != look)
                {
                    continue;
                }

                float end = PatternEnd(road, settings.DotTrimEnd);
                for (float distance = settings.DotTrimStart; distance <= end; distance += dots.Spacing)
                {
                    painter.BeginPath();
                    painter.Arc(road.Road.PointAt(distance), dots.Size / 2f, Angle.Degrees(0f), Angle.Degrees(360f));
                    painter.ClosePath();
                    painter.Fill();
                }
            }
        }

        private void DrawDashes(Painter2D painter, RoadStroke stroke)
        {
            float period = settings.OpenDashLength + settings.OpenGapLength;
            foreach (DrawnRoad road in roads)
            {
                if (road.Look != MapRoadLook.Open)
                {
                    continue;
                }

                float end = PatternEnd(road, settings.OpenTrimEnd);
                for (float start = settings.OpenTrimStart; start < end; start += period)
                {
                    road.Road.Slice(start, Mathf.Min(start + settings.OpenDashLength, end), piece);
                    StrokeLine(painter, piece, stroke);
                }
            }
        }

        private void DrawPath(Painter2D painter, RoadStroke stroke)
        {
            foreach (DrawnRoad road in roads)
            {
                if (road.Look == MapRoadLook.Path && road.Fill > 0f)
                {
                    road.Road.Slice(0f, road.Fill * road.Road.Length, piece);
                    StrokeLine(painter, piece, stroke);
                }
            }
        }

        /// <summary>How far along a road its pattern runs: short of its end by the trim (more into the boss), and no further than its fill.</summary>
        private float PatternEnd(DrawnRoad road, float trimEnd)
        {
            float trim = road.Road.EndsAtBoss ? Mathf.Max(trimEnd, settings.BossTrimEnd) : trimEnd;
            return Mathf.Min(road.Road.Length - trim, road.Fill * road.Road.Length);
        }

        private static void StrokeLine(Painter2D painter, IReadOnlyList<Vector2> points, RoadStroke stroke)
        {
            painter.lineWidth = stroke.Width;
            painter.strokeColor = stroke.Color;
            painter.BeginPath();
            painter.MoveTo(points[0]);
            for (int i = 1; i < points.Count; i++)
            {
                painter.LineTo(points[i]);
            }

            painter.Stroke();
        }
    }
}
