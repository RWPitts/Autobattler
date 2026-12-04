using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Random = UnityEngine.Random;

namespace Autobattler
{
    /// <summary>
    /// The transient visuals of the prep screen's feedback, drawn as UI elements in one overlay layer: particle bursts,
    /// coins flying to a spot, expanding rings, flashes and ghost copies of a unit's shape. Everything runs on real
    /// time and cleans up after itself. Positions are panel points, the same space as an element's world bound.
    /// </summary>
    public sealed class PanelEffects
    {
        private const float HUGE_RADIUS = 1000f;
        private const float MAX_STEP_SECONDS = 0.1f;
        private const float DRIFT_FADE_START = 0.4f;

        private readonly VisualElement layer;
        private readonly EffectLibrary library;
        private readonly List<Particle> particles = new List<Particle>();
        private readonly Stack<VisualElement> spare = new Stack<VisualElement>();
        private IVisualElementScheduledItem driver;
        private float lastTime;

        /// <param name="library">Where <see cref="Play"/> finds its effects; null for a layer that only draws the plain effects.</param>
        public PanelEffects(VisualElement layer, EffectLibrary library = null)
        {
            this.layer = layer;
            this.library = library;
        }

        /// <summary>
        /// Plays a library effect once as a flipbook over <paramref name="center"/>. One size unit of the entry is
        /// <paramref name="unitPixels"/> pixels (pass the width of the slot or icon it sits on). Does nothing for an
        /// empty or unknown name, or when the layer has no library.
        /// </summary>
        public void Play(string effectName, Vector2 center, float unitPixels)
        {
            if (library == null || !library.TryGet(effectName, out EffectEntry entry) || entry.Frames == null || entry.Frames.Length == 0)
            {
                return;
            }

            VisualElement picture = Take();
            Vector2 shifted = center + new Vector2(entry.Offset.x, -entry.Offset.y) * unitPixels;
            Place(picture, shifted, entry.Size * unitPixels);
            picture.style.backgroundColor = Color.clear;
            picture.style.unityBackgroundImageTintColor = entry.Tint;
            SetRadius(picture, 0f);

            int shown = -1;
            PanelTween.Run(
                picture,
                entry.Seconds,
                progress =>
                {
                    int frame = Mathf.Min(Mathf.FloorToInt(progress * entry.Frames.Length), entry.Frames.Length - 1);
                    if (frame != shown)
                    {
                        shown = frame;
                        picture.style.backgroundImage = new StyleBackground(entry.Frames[frame]);
                    }
                },
                () => Recycle(picture));
        }

        /// <summary>Throws <paramref name="count"/> small round particles out from a point; they slow down, shrink and fade over <paramref name="seconds"/>.</summary>
        public void Burst(Vector2 center, Color color, int count, float speed, float size, float seconds)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 direction = Random.insideUnitCircle.normalized;
                Add(new Particle(Take(), center, direction * (speed * Random.Range(0.4f, 1f)), color, size * Random.Range(0.7f, 1.3f), seconds * Random.Range(0.7f, 1.2f), 0f));
            }
        }

        /// <summary>Sends a coin from one point to another on a curve, speeding up as it goes, and calls <paramref name="onArrive"/> when it lands.</summary>
        public void Fly(Vector2 from, Vector2 to, Color color, float size, float seconds, float delaySeconds, float arcPixels, Action onArrive)
        {
            var coin = new Particle(Take(), from, Vector2.zero, color, size, seconds, delaySeconds);
            coin.SetFlight(to, arcPixels * (Random.value < 0.5f ? -1f : 1f), onArrive);
            Add(coin);
        }

        /// <summary>A circle outline that grows from <paramref name="startSize"/> to <paramref name="endSize"/> (pixels across) while it fades out.</summary>
        public void Ring(Vector2 center, float startSize, float endSize, Color color, float seconds, float thickness)
        {
            VisualElement ring = Take();
            ring.style.backgroundColor = Color.clear;
            ring.style.borderTopWidth = ring.style.borderBottomWidth = ring.style.borderLeftWidth = ring.style.borderRightWidth = thickness;
            ring.style.borderTopColor = ring.style.borderBottomColor = ring.style.borderLeftColor = ring.style.borderRightColor = color;
            SetRadius(ring, HUGE_RADIUS);
            PanelTween.Run(
                ring,
                seconds,
                progress =>
                {
                    Place(ring, center, Mathf.Lerp(startSize, endSize, Easing.OutCubic(progress)));
                    ring.style.opacity = 1f - progress;
                },
                () => Recycle(ring));
        }

        /// <summary>A rounded rectangle of one colour laid over <paramref name="area"/> that fades out.</summary>
        public void Flash(Rect area, Color color, float seconds)
        {
            VisualElement flash = Take();
            flash.style.left = area.x;
            flash.style.top = area.y;
            flash.style.width = area.width;
            flash.style.height = area.height;
            flash.style.backgroundColor = color;
            SetRadius(flash, 10f);
            PanelTween.Run(flash, seconds, progress => flash.style.opacity = 1f - progress, () => Recycle(flash));
        }

        /// <summary>
        /// A word over <paramref name="center"/> ("Pair!") styled by <paramref name="ussClass"/>: it pops in to
        /// <paramref name="overshoot"/> times its size, rises <paramref name="risePixels"/> and fades over
        /// <paramref name="seconds"/>. The class should centre the label on its point (translate -50% -50%).
        /// </summary>
        public void Callout(Vector2 center, string text, string ussClass, float seconds, float overshoot, float risePixels)
        {
            const float POP_SHARE = 0.3f;
            const float FADE_FROM = 0.6f;
            var label = new Label(text);
            label.AddToClassList(ussClass);
            Adopt(label);
            label.style.left = center.x;
            PanelTween.Run(
                label,
                seconds,
                progress =>
                {
                    label.style.top = center.y - risePixels * Easing.OutCubic(progress);
                    label.style.scale = new Scale(Vector3.one * Easing.Pop(progress / POP_SHARE, overshoot));
                    label.style.opacity = 1f - Mathf.Clamp01((progress - FADE_FROM) / (1f - FADE_FROM));
                },
                () => Discard(label));
        }

        /// <summary>A copy of a unit's shape over <paramref name="area"/>, for the caller to move and fade. Give it back with <see cref="Release"/>.</summary>
        public VisualElement Ghost(Rect area, Sprite sprite, Color tint)
        {
            VisualElement ghost = Take();
            ghost.style.left = area.x;
            ghost.style.top = area.y;
            ghost.style.width = area.width;
            ghost.style.height = area.height;
            ghost.style.backgroundColor = Color.clear;
            ghost.style.borderTopLeftRadius = ghost.style.borderTopRightRadius = ghost.style.borderBottomLeftRadius = ghost.style.borderBottomRightRadius = 0f;
            UnitIcons.ShowShape(ghost, sprite, tint);
            return ghost;
        }

        /// <summary>Puts a ghost (or any element taken from this layer) away.</summary>
        public void Release(VisualElement element)
        {
            Recycle(element);
        }

        /// <summary>Adds an element of your own to the layer (a card copy, say), drawn above the effects so far. Take it away again with <see cref="Discard"/>.</summary>
        public void Adopt(VisualElement element)
        {
            element.pickingMode = PickingMode.Ignore;
            element.style.position = Position.Absolute;
            layer.Add(element);
        }

        /// <summary>Removes an element added with <see cref="Adopt"/> for good.</summary>
        public void Discard(VisualElement element)
        {
            element.RemoveFromHierarchy();
        }

        private VisualElement Take()
        {
            VisualElement element = spare.Count > 0 ? spare.Pop() : new VisualElement { pickingMode = PickingMode.Ignore };
            element.style.position = Position.Absolute;
            element.style.display = DisplayStyle.Flex;
            element.style.opacity = 1f;
            element.style.scale = StyleKeyword.Null;
            element.style.translate = StyleKeyword.Null;
            element.style.backgroundImage = StyleKeyword.Null;
            element.style.unityBackgroundImageTintColor = StyleKeyword.Null;
            element.style.borderTopWidth = element.style.borderBottomWidth = element.style.borderLeftWidth = element.style.borderRightWidth = 0f;
            layer.Add(element);
            return element;
        }

        private void Recycle(VisualElement element)
        {
            element.style.display = DisplayStyle.None;
            element.Clear();
            if (element.parent == layer)
            {
                spare.Push(element);
            }
        }

        private void Add(Particle particle)
        {
            particles.Add(particle);
            if (driver == null)
            {
                lastTime = Time.realtimeSinceStartup;
                driver = layer.schedule.Execute(Step).Every(1);
            }
            else
            {
                driver.Resume();
                lastTime = Time.realtimeSinceStartup;
            }

            particle.Apply();
        }

        private void Step()
        {
            float now = Time.realtimeSinceStartup;
            float dt = Mathf.Min(now - lastTime, MAX_STEP_SECONDS);
            lastTime = now;

            for (int i = particles.Count - 1; i >= 0; i--)
            {
                Particle particle = particles[i];
                if (particle.Advance(dt))
                {
                    particle.Apply();
                    continue;
                }

                particle.Finish();
                Recycle(particle.Element);
                particles.RemoveAt(i);
            }

            if (particles.Count == 0)
            {
                driver.Pause();
            }
        }

        private static void Place(VisualElement element, Vector2 center, float size)
        {
            element.style.left = center.x - size * 0.5f;
            element.style.top = center.y - size * 0.5f;
            element.style.width = size;
            element.style.height = size;
        }

        private static void SetRadius(VisualElement element, float radius)
        {
            element.style.borderTopLeftRadius = element.style.borderTopRightRadius = element.style.borderBottomLeftRadius = element.style.borderBottomRightRadius = radius;
        }

        /// <summary>One round particle: a free one that drifts and fades, or a coin flying to a target.</summary>
        private sealed class Particle
        {
            private readonly float size;
            private readonly float life;
            private Vector2 position;
            private Vector2 velocity;
            private float age;
            private bool isFlying;
            private Vector2 origin;
            private Vector2 target;
            private float arc;
            private Action onArrive;

            public Particle(VisualElement element, Vector2 position, Vector2 velocity, Color color, float size, float life, float delaySeconds)
            {
                Element = element;
                this.position = position;
                this.velocity = velocity;
                this.size = size;
                this.life = Mathf.Max(life, 0.01f);
                age = -delaySeconds;
                element.style.backgroundColor = color;
                SetRadius(element, HUGE_RADIUS);
            }

            public VisualElement Element { get; }

            public void SetFlight(Vector2 flightTarget, float arcPixels, Action arrive)
            {
                isFlying = true;
                origin = position;
                target = flightTarget;
                arc = arcPixels;
                onArrive = arrive;
            }

            /// <summary>Moves on by <paramref name="dt"/> seconds. False when the particle has run its course.</summary>
            public bool Advance(float dt)
            {
                age += dt;
                if (age >= life)
                {
                    return false;
                }

                if (age < 0f)
                {
                    return true;
                }

                float progress = age / life;
                if (isFlying)
                {
                    Vector2 sideways = new Vector2(-(target - origin).y, (target - origin).x).normalized * (arc * Mathf.Sin(progress * Mathf.PI));
                    position = Vector2.Lerp(origin, target, Easing.InQuad(progress)) + sideways;
                }
                else
                {
                    position += velocity * dt;
                    velocity *= Mathf.Max(0f, 1f - 4f * dt);
                }

                return true;
            }

            public void Apply()
            {
                bool shown = age >= 0f;
                Element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
                if (!shown)
                {
                    return;
                }

                float progress = Mathf.Clamp01(age / life);
                float fade = isFlying ? 1f : 1f - Mathf.Clamp01((progress - DRIFT_FADE_START) / (1f - DRIFT_FADE_START));
                float shrink = isFlying ? 1f : Mathf.Lerp(1f, 0.4f, progress);
                Element.style.opacity = fade;
                Place(Element, position, size * shrink);
            }

            public void Finish()
            {
                if (isFlying)
                {
                    onArrive?.Invoke();
                }
            }
        }
    }
}
