using UnityEngine;

namespace Autobattler
{
    /// <summary>Shakes the camera it sits on: a random offset that fades out over a short time. Runs in real time, not on the playback clock.</summary>
    public sealed class ScreenShake : MonoBehaviour
    {
        [SerializeField, Min(0.01f), Tooltip("Real seconds a shake takes to fade out.")]
        private float seconds = 0.18f;

        private Vector3 restPosition;
        private float strength;
        private float timeLeft;

        private void Awake()
        {
            restPosition = transform.position;
        }

        /// <summary>Starts a shake of up to <paramref name="worldStrength"/> world units. A weaker shake never cuts a stronger one short.</summary>
        public void Shake(float worldStrength)
        {
            float current = strength * Mathf.Clamp01(timeLeft / seconds);
            if (worldStrength >= current)
            {
                strength = worldStrength;
                timeLeft = seconds;
            }
        }

        public void Clear()
        {
            timeLeft = 0f;
            transform.position = restPosition;
        }

        private void LateUpdate()
        {
            if (timeLeft <= 0f)
            {
                return;
            }

            timeLeft -= Time.unscaledDeltaTime;
            float fade = Mathf.Clamp01(timeLeft / seconds);
            Vector2 offset = Random.insideUnitCircle * (strength * fade);
            transform.position = restPosition + new Vector3(offset.x, offset.y, 0f);
        }
    }
}
