using System.Collections.Generic;
using UnityEngine;

namespace Autobattler
{
    /// <summary>Flies small visual-only projectiles from one point to another on the playback clock. The hit itself is shown by the director.</summary>
    public sealed class ProjectileLauncher : MonoBehaviour
    {
        [SerializeField, Tooltip("The sprite every projectile is drawn with.")]
        private Sprite sprite;

        [SerializeField, Min(0.01f), Tooltip("Projectile size in world units (a cell is 1).")]
        private float size = 0.25f;

        [SerializeField, Tooltip("Sorting order of the projectiles: above the units, below the bars.")]
        private int sortingOrder = 150;

        private readonly List<Flight> flights = new List<Flight>();
        private readonly Stack<GameObject> spare = new Stack<GameObject>();

        public void Launch(Vector3 from, Vector3 to, Color color, float startTime, float seconds)
        {
            GameObject shot = spare.Count > 0 ? spare.Pop() : CreateShot();
            shot.GetComponent<SpriteRenderer>().color = color;
            shot.SetActive(true);
            flights.Add(new Flight(shot, from, to, startTime, seconds));
        }

        /// <summary>Moves every projectile to where it is at playback time <paramref name="now"/> and retires the ones that landed.</summary>
        public void Advance(float now)
        {
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                Flight flight = flights[i];
                float progress = Mathf.Clamp01((now - flight.Start) / flight.Seconds);
                flight.Shot.transform.position = Vector3.Lerp(flight.From, flight.To, progress);
                if (progress >= 1f)
                {
                    flight.Shot.SetActive(false);
                    spare.Push(flight.Shot);
                    flights.RemoveAt(i);
                }
            }
        }

        /// <summary>Drops every projectile in flight, for a replay.</summary>
        public void Clear()
        {
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                flights[i].Shot.SetActive(false);
                spare.Push(flights[i].Shot);
            }

            flights.Clear();
        }

        private GameObject CreateShot()
        {
            var shot = new GameObject("Projectile");
            shot.transform.SetParent(transform, false);
            shot.transform.localScale = new Vector3(size, size, 1f);
            SpriteRenderer shotRenderer = shot.AddComponent<SpriteRenderer>();
            shotRenderer.sprite = sprite;
            shotRenderer.sortingOrder = sortingOrder;
            return shot;
        }

        private readonly struct Flight
        {
            public Flight(GameObject shot, Vector3 from, Vector3 to, float start, float seconds)
            {
                Shot = shot;
                From = from;
                To = to;
                Start = start;
                Seconds = seconds;
            }

            public GameObject Shot { get; }
            public Vector3 From { get; }
            public Vector3 To { get; }
            public float Start { get; }
            public float Seconds { get; }
        }
    }
}
