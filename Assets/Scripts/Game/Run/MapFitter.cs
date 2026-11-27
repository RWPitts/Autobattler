using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// Keeps the map's fixed 1920x1080 canvas on one screen: each time the map view changes size, it scales the canvas to fit
    /// the view (keeping its shape) and centres it.
    /// </summary>
    public sealed class MapFitter
    {
        private readonly VisualElement view;
        private readonly VisualElement canvas;

        /// <param name="view">The element the map fills (the element named "map-view").</param>
        /// <param name="canvas">The map canvas inside it (the element named "map-canvas").</param>
        public MapFitter(VisualElement view, VisualElement canvas)
        {
            this.view = view;
            this.canvas = canvas;
            canvas.style.transformOrigin = new TransformOrigin(0, 0);
            view.RegisterCallback<GeometryChangedEvent>(_ => Fit());
        }

        private void Fit()
        {
            float width = view.resolvedStyle.width;
            float height = view.resolvedStyle.height;
            if (float.IsNaN(width) || float.IsNaN(height) || width <= 0f || height <= 0f)
            {
                return;
            }

            float scale = Mathf.Min(width / MapLayout.CANVAS_WIDTH, height / MapLayout.CANVAS_HEIGHT);
            canvas.style.scale = new Scale(new Vector2(scale, scale));
            canvas.style.left = (width - MapLayout.CANVAS_WIDTH * scale) / 2f;
            canvas.style.top = (height - MapLayout.CANVAS_HEIGHT * scale) / 2f;
        }
    }
}
