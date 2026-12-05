using System.Collections.Generic;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Flies small visual-only projectiles from one point to another on the playback clock: a bow unit's own arrow, or
    /// else a dot in the team colour. The hit itself is shown by the director.
    /// </summary>
    public sealed class ProjectileLauncher : MonoBehaviour
    {
        [SerializeField, Tooltip("The dot a projectile is drawn with when its shooter has no shot of its own.")]
        private Sprite sprite;

        [SerializeField, Min(0.01f), Tooltip("Size of the dot in world units (a cell is 1).")]
        private float size = 0.25f;

        [SerializeField, Tooltip("Sorting order of the projectiles: above the units, below the bars.")]
        private int sortingOrder = 150;

        private readonly List<Flight> flights = new List<Flight>();
        private readonly Stack<GameObject> spare = new Stack<GameObject>();

        /// <param name="ownSprite">The shooter's own shot (a bow unit's arrow), flown untinted and pointing along its flight; null flies the dot in <paramref name="teamColor"/>.</param>
        /// <param name="ownScale">The world scale of the shooter's own shot.</param>
        public void Launch(Vector3 from, Vector3 to, Color teamColor, float startTime, float seconds, Sprite ownSprite = null, Vector3 ownScale = default)
        {
            ShotLook look = ShotLook.For(ownSprite, ownScale, teamColor, sprite, size);
            GameObject shot = spare.Count > 0 ? spare.Pop() : CreateShot();
            SpriteRenderer shotRenderer = shot.GetComponent<SpriteRenderer>();
            shotRenderer.sprite = look.Sprite;
            shotRenderer.color = look.Color;
            bool flipY = false;
            shot.transform.rotation = look.PointsAlongFlight ? ShotLook.RotationAlong(from, to, out flipY) : Quaternion.identity;
            shotRenderer.flipY = flipY;
            Vector3 parentScale = transform.lossyScale;
            shot.transform.localScale = new Vector3(look.Scale.x / parentScale.x, look.Scale.y / parentScale.y, 1f);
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
            SpriteRenderer shotRenderer = shot.AddComponent<SpriteRenderer>();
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
