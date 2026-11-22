using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Autobattler
{
    /// <summary>The kinds of particle burst the battle screen emits.</summary>
    public enum BurstKind
    {
        Hit,
        Crit,
        Heal,
        StatusApplied,
        Death
    }

    /// <summary>
    /// Emits little bursts of particles into the one particle system on this object (emission off, world space).
    /// Each kind has its own count, speed, size and lifetime; the caller picks the colour.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class ParticleBursts : MonoBehaviour
    {
        [SerializeField, Tooltip("One entry per burst kind.")]
        private BurstSettings[] bursts;

        private readonly Dictionary<BurstKind, BurstSettings> settingsByKind = new Dictionary<BurstKind, BurstSettings>();
        private ParticleSystem system;

        private void Awake()
        {
            system = GetComponent<ParticleSystem>();
            foreach (BurstSettings settings in bursts)
            {
                settingsByKind[settings.Kind] = settings;
            }

            system.Play();
        }

        public void Emit(BurstKind kind, Vector3 position, Color color)
        {
            if (!settingsByKind.TryGetValue(kind, out BurstSettings settings))
            {
                return;
            }

            var emitParams = new ParticleSystem.EmitParams { position = position, startColor = color, applyShapeToPosition = false };
            for (int i = 0; i < settings.Count; i++)
            {
                Vector2 direction = Random.insideUnitCircle.normalized;
                emitParams.velocity = (Vector3)(direction * (settings.Speed * Random.Range(0.4f, 1f)) + settings.Drift);
                emitParams.startSize = settings.Size * Random.Range(0.7f, 1.3f);
                emitParams.startLifetime = settings.Lifetime * Random.Range(0.7f, 1.2f);
                system.Emit(emitParams, 1);
            }
        }

        public void Clear()
        {
            system.Clear();
        }

        [Serializable]
        private struct BurstSettings
        {
            [SerializeField, Tooltip("Which kind of burst this entry tunes.")]
            private BurstKind kind;

            [SerializeField, Min(1), Tooltip("How many particles one burst emits.")]
            private int count;

            [SerializeField, Min(0f), Tooltip("Fastest speed a particle starts with, in world units per second. Each gets 40 to 100 percent of it, in a random direction.")]
            private float speed;

            [SerializeField, Min(0.01f), Tooltip("Particle size in world units (a cell is 1).")]
            private float size;

            [SerializeField, Min(0.05f), Tooltip("Seconds a particle lives.")]
            private float lifetime;

            [SerializeField, Tooltip("A steady push added to every particle's start velocity, such as upward for healing sparkles.")]
            private Vector2 drift;

            public BurstKind Kind => kind;
            public int Count => count;
            public float Speed => speed;
            public float Size => size;
            public float Lifetime => lifetime;
            public Vector2 Drift => drift;
        }
    }
}
