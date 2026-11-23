using System.Collections.Generic;
using UnityEngine;

namespace Autobattler
{
    /// <summary>The ring that grows outward when an area ability goes off, up to the ability's radius. Runs in real time.</summary>
    public sealed class CastRings : MonoBehaviour
    {
        [SerializeField, Tooltip("The ring sprite, one world unit wide.")]
        private Sprite ringSprite;

        [SerializeField, Min(0.05f), Tooltip("Real seconds a ring takes to grow to its full size and fade out.")]
        private float seconds = 0.35f;

        [SerializeField, Range(0f, 1f), Tooltip("How big a ring starts, as a share of its full size.")]
        private float startScale = 0.2f;

        [SerializeField, Range(0f, 1f), Tooltip("How opaque a ring is when it starts, before it fades out.")]
        private float startAlpha = 0.9f;

        [SerializeField, Tooltip("Sorting order of the rings: above the units, below the bars.")]
        private int sortingOrder = 140;

        private readonly List<Ring> rings = new List<Ring>();
        private readonly Stack<SpriteRenderer> spare = new Stack<SpriteRenderer>();

        /// <summary>Starts a ring at <paramref name="position"/> that grows to <paramref name="radius"/> world units (x across, y up), an oval when they differ.</summary>
        public void Spawn(Vector3 position, Vector2 radius, Color color)
        {
            SpriteRenderer ring = spare.Count > 0 ? spare.Pop() : CreateRenderer();
            ring.transform.position = position;
            ring.gameObject.SetActive(true);
            rings.Add(new Ring(ring, radius * 2f, color, Time.unscaledTime));
            Apply(rings[rings.Count - 1], Time.unscaledTime);
        }

        public void Clear()
        {
            foreach (Ring ring in rings)
            {
                Retire(ring.Renderer);
            }

            rings.Clear();
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            for (int i = rings.Count - 1; i >= 0; i--)
            {
                if (now - rings[i].StartTime >= seconds)
                {
                    Retire(rings[i].Renderer);
                    rings.RemoveAt(i);
                }
                else
                {
                    Apply(rings[i], now);
                }
            }
        }

        private void Apply(Ring ring, float now)
        {
            float progress = Mathf.Clamp01((now - ring.StartTime) / seconds);
            float grown = 1f - (1f - progress) * (1f - progress);
            Vector2 diameter = ring.Diameter * Mathf.Lerp(startScale, 1f, grown);
            ring.Renderer.transform.localScale = new Vector3(diameter.x, diameter.y, 1f);
            Color color = ring.Color;
            color.a = startAlpha * (1f - progress);
            ring.Renderer.color = color;
        }

        private SpriteRenderer CreateRenderer()
        {
            var ring = new GameObject("CastRing");
            ring.transform.SetParent(transform, false);
            SpriteRenderer ringRenderer = ring.AddComponent<SpriteRenderer>();
            ringRenderer.sprite = ringSprite;
            ringRenderer.sortingOrder = sortingOrder;
            return ringRenderer;
        }

        private void Retire(SpriteRenderer ring)
        {
            ring.gameObject.SetActive(false);
            spare.Push(ring);
        }

        private readonly struct Ring
        {
            public Ring(SpriteRenderer renderer, Vector2 diameter, Color color, float startTime)
            {
                Renderer = renderer;
                Diameter = diameter;
                Color = color;
                StartTime = startTime;
            }

            public SpriteRenderer Renderer { get; }
            public Vector2 Diameter { get; }
            public Color Color { get; }
            public float StartTime { get; }
        }
    }
}
