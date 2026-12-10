using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>Slow, decorative embers along the edges of a Wildwood view.</summary>
    public sealed class ShardEmbers : VisualElement
    {
        private const int EMBER_COUNT = 12;
        private const float DRIFT_SECONDS = 9f;
        private const float DRIFT_HEIGHT = 0.12f;
        private const int REFRESH_MS = 40;

        public ShardEmbers()
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = style.top = style.right = style.bottom = 0;
            generateVisualContent += Draw;
            schedule.Execute(MarkDirtyRepaint).Every(REFRESH_MS);
        }

        private void Draw(MeshGenerationContext context)
        {
            Vector2 size = contentRect.size;
            float time = Time.realtimeSinceStartup / DRIFT_SECONDS;
            Painter2D painter = context.painter2D;
            for (int i = 0; i < EMBER_COUNT; i++)
            {
                float progress = Mathf.Repeat(time * (1f + i % 3 * 0.13f) + i * 0.31f, 1f);
                float nearEdge = 0.035f + (i * 7 % 11) * 0.013f;
                float x = ((i % 2 == 0 ? nearEdge : 1f - nearEdge) + Mathf.Sin(progress * Mathf.PI) * 0.014f) * size.x;
                float y = (0.56f + (i * 5 % 7) * 0.04f - progress * DRIFT_HEIGHT) * size.y;
                float radius = 1.5f + i % 3 * 0.65f;
                painter.fillColor = new Color(1f, 0.68f, 0.30f, Mathf.Sin(progress * Mathf.PI) * 0.55f);
                painter.BeginPath();
                painter.MoveTo(new Vector2(x, y - radius));
                painter.LineTo(new Vector2(x + radius, y));
                painter.LineTo(new Vector2(x, y + radius));
                painter.LineTo(new Vector2(x - radius, y));
                painter.ClosePath();
                painter.Fill();
            }
        }
    }
}
