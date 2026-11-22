using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// Keeps the map's scroll view where the player is: the first request after a reset jumps there, later ones glide, and the
    /// mouse wheel (a fixed step per click) and a drag on the empty map scroll it by hand. It waits for the view's layout, which is not ready on the
    /// frame the map is built.
    /// </summary>
    public sealed class MapScroller
    {
        private const float SETTLED_DISTANCE = 1f;

        private readonly ScrollView scroll;
        private readonly MapSettings settings;
        private IVisualElementScheduledItem glide;
        private IVisualElementScheduledItem retry;
        private float requestedFocus;
        private bool hasRequest;
        private float lastTarget = float.NaN;
        private int dragPointer = -1;
        private float dragStartPointer;
        private float dragStartOffset;

        /// <param name="scroll">The map's scroll view.</param>
        /// <param name="canvas">The map inside it: a drag that starts on it (not on a stop) scrolls the map.</param>
        public MapScroller(ScrollView scroll, VisualElement canvas, MapSettings settings)
        {
            this.scroll = scroll;
            this.settings = settings;
            scroll.RegisterCallback<WheelEvent>(Wheel, TrickleDown.TrickleDown);
            canvas.RegisterCallback<PointerDownEvent>(StartDrag);
            canvas.RegisterCallback<PointerMoveEvent>(Drag);
            canvas.RegisterCallback<PointerUpEvent>(EndDrag);
            canvas.RegisterCallback<PointerCaptureOutEvent>(_ => dragPointer = -1);
        }

        /// <summary>Forgets where the map was, so the next <see cref="Follow"/> jumps instead of gliding. Call when the map is rebuilt.</summary>
        public void Reset()
        {
            glide?.Pause();
            retry?.Pause();
            glide = null;
            retry = null;
            hasRequest = false;
            lastTarget = float.NaN;
        }

        /// <summary>Scrolls so this height of the map canvas sits <see cref="MapSettings.ScrollFocusFromBottom"/> of the way up the view.</summary>
        public void Follow(float focusY)
        {
            requestedFocus = focusY;
            hasRequest = true;
            if (!TryApply() && retry == null)
            {
                retry = scroll.schedule.Execute(() => TryApply()).Every(16);
            }
        }

        /// <summary>Where the scroll offset should be: the focus that far up the view, kept inside the map.</summary>
        public static float TargetOffset(float focusY, float viewHeight, float contentHeight, float focusFromBottom)
        {
            float maxOffset = Mathf.Max(0f, contentHeight - viewHeight);
            return Mathf.Clamp(focusY - viewHeight * (1f - focusFromBottom), 0f, maxOffset);
        }

        /// <summary>Applies the pending request if the view has its layout. Returns whether there is nothing left to apply.</summary>
        private bool TryApply()
        {
            if (!hasRequest)
            {
                StopRetrying();
                return true;
            }

            float viewHeight = scroll.contentViewport.layout.height;
            float contentHeight = scroll.contentContainer.layout.height;
            if (float.IsNaN(viewHeight) || float.IsNaN(contentHeight) || viewHeight <= 0f || contentHeight <= viewHeight)
            {
                return false;
            }

            float target = TargetOffset(requestedFocus, viewHeight, contentHeight, settings.ScrollFocusFromBottom);
            if (!float.IsNaN(lastTarget) && Mathf.Abs(target - lastTarget) < SETTLED_DISTANCE)
            {
                Finish();
                return true;
            }

            glide?.Pause();
            if (float.IsNaN(lastTarget))
            {
                scroll.scrollOffset = new Vector2(0f, target);
                if (Mathf.Abs(scroll.scrollOffset.y - target) > SETTLED_DISTANCE)
                {
                    return false;
                }

                lastTarget = target;
                Finish();
                return true;
            }

            lastTarget = target;
            float from = scroll.scrollOffset.y;
            glide = PanelTween.Run(scroll, settings.ScrollSeconds, progress => scroll.scrollOffset = new Vector2(0f, Mathf.Lerp(from, target, Easing.OutCubic(progress))));
            Finish();
            return true;
        }

        private void Finish()
        {
            hasRequest = false;
            StopRetrying();
        }

        private void StopRetrying()
        {
            retry?.Pause();
            retry = null;
        }

        /// <summary>One fixed step per wheel event, whatever the size of its delta: the scroll view's own scaling is far too big with the Input System.</summary>
        private void Wheel(WheelEvent evt)
        {
            evt.StopImmediatePropagation();
            if (Mathf.Approximately(evt.delta.y, 0f))
            {
                return;
            }

            glide?.Pause();
            scroll.scrollOffset = new Vector2(0f, scroll.scrollOffset.y + Mathf.Sign(evt.delta.y) * settings.WheelScrollStep);
        }

        private void StartDrag(PointerDownEvent evt)
        {
            if (evt.target != evt.currentTarget || evt.button != 0 || dragPointer >= 0)
            {
                return;
            }

            glide?.Pause();
            dragPointer = evt.pointerId;
            dragStartPointer = evt.position.y;
            dragStartOffset = scroll.scrollOffset.y;
            ((VisualElement)evt.currentTarget).CapturePointer(dragPointer);
        }

        private void Drag(PointerMoveEvent evt)
        {
            if (evt.pointerId == dragPointer)
            {
                scroll.scrollOffset = new Vector2(0f, dragStartOffset - (evt.position.y - dragStartPointer));
            }
        }

        private void EndDrag(PointerUpEvent evt)
        {
            if (evt.pointerId == dragPointer)
            {
                ((VisualElement)evt.currentTarget).ReleasePointer(dragPointer);
                dragPointer = -1;
            }
        }
    }
}
