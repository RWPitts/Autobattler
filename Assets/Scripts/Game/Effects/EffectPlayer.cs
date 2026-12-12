using System.Collections.Generic;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Plays the library's flipbook effects as world-space sprites on the battle board: one-shots at a point, projectiles
    /// that fly from one point to another, and loops that follow a unit until they are stopped. Everything is pooled and
    /// runs on the playback clock (<see cref="Advance"/>), so the speed buttons scale it, a hit-stop or a pause freezes
    /// it and <see cref="Clear"/> drops it between fights.
    /// </summary>
    public sealed class EffectPlayer : MonoBehaviour
    {
        /// <summary>Returned by <see cref="Follow"/> when there was nothing to play.</summary>
        public const int NO_HANDLE = -1;

        /// <summary>Sorting order of the effects at a unit's feet: on the ground, above the board and below every unit's bars.</summary>
        private const int GROUND_SORTING_ORDER = UnitBars.DEFAULT_SORTING_ORDER - 1;

        [SerializeField, Tooltip("Where the effects come from.")]
        private EffectLibrary library;

        [SerializeField, Tooltip("Sorting order of effects drawn over the units: above the bodies and projectiles, below the bars.")]
        private int frontSortingOrder = 160;

        private readonly List<Playing> playing = new List<Playing>();
        private readonly Stack<SpriteRenderer> spare = new Stack<SpriteRenderer>();
        private float now;
        private int nextHandle;

        /// <summary>
        /// Plays <paramref name="effectName"/> once for an action by the unit at <paramref name="source"/> on
        /// <paramref name="place"/>: drawn on the place, or (a source-anchored swing) on the source moved toward the place,
        /// and facing from one toward the other. False when the name is empty or unknown.
        /// </summary>
        /// <param name="startTime">Playback clock seconds the effect began (a past time plays it from part way in).</param>
        /// <param name="teamColor">The acting unit's team colour, which an entry with a team tint is pulled toward.</param>
        /// <param name="sizeScale">Multiplies the entry's size, for an area ability's radius.</param>
        public bool PlayAt(string effectName, Vector3 place, Vector3 source, float startTime, Color teamColor, float sizeScale = 1f)
        {
            if (!TryTake(effectName, out EffectEntry entry))
            {
                return false;
            }

            Vector3 way = place - source;
            Vector3 at = entry.Anchor == EffectAnchor.Source && way.sqrMagnitude > 0.0001f ? source + way.normalized * entry.Reach : place;
            Color tint = entry.Tint * Color.Lerp(Color.white, teamColor, entry.TeamTint);
            Add(new Playing(entry, at, place, source, startTime, 0f, sizeScale, tint, null, NO_HANDLE));
            return true;
        }

        /// <summary>Plays an effect on a place from the playback clock as it stands now, with no acting unit (a status, a death, a rank-up).</summary>
        public bool PlayNow(string effectName, Vector3 place, float sizeScale = 1f)
        {
            return PlayAt(effectName, place, place, now, Color.white, sizeScale);
        }

        /// <summary>Flies a looping picture from one point to another over <paramref name="seconds"/> of playback time, turned toward where it goes. False when the name is empty or unknown.</summary>
        public bool Fly(string effectName, Vector3 from, Vector3 to, float startTime, float seconds)
        {
            if (!TryTake(effectName, out EffectEntry entry))
            {
                return false;
            }

            Add(new Playing(entry, from, to, from, startTime, Mathf.Max(0.01f, seconds), 1f, entry.Tint, null, NO_HANDLE));
            return true;
        }

        /// <summary>Starts a loop on a unit that follows it until <see cref="Stop"/>. Returns a handle to stop it with, or <see cref="NO_HANDLE"/>.</summary>
        public int Follow(string effectName, UnitView unit)
        {
            if (!TryTake(effectName, out EffectEntry entry))
            {
                return NO_HANDLE;
            }

            int handle = nextHandle++;
            Add(new Playing(entry, unit.Position, unit.Position, unit.Position, now, 0f, 1f, entry.Tint, unit, handle));
            return handle;
        }

        /// <summary>
        /// Starts a loop that stays on <paramref name="place"/> (the ground under a burning cell) until <see cref="Stop"/>, pulled toward
        /// <paramref name="teamColor"/> as far as its entry's team tint says. Returns a handle to stop it with, or <see cref="NO_HANDLE"/>.
        /// </summary>
        public int Loop(string effectName, Vector3 place, Color teamColor)
        {
            if (!TryTake(effectName, out EffectEntry entry))
            {
                return NO_HANDLE;
            }

            int handle = nextHandle++;
            Color tint = entry.Tint * Color.Lerp(Color.white, teamColor, entry.TeamTint);
            Add(new Playing(entry, place, place, place, now, 0f, 1f, tint, null, handle));
            return handle;
        }

        /// <summary>Ends a loop started with <see cref="Follow"/> or <see cref="Loop"/> at the next <see cref="Advance"/>.</summary>
        public void Stop(int handle)
        {
            foreach (Playing effect in playing)
            {
                if (effect.Handle == handle)
                {
                    effect.IsStopped = true;
                }
            }
        }

        /// <summary>Moves every effect to playback time <paramref name="clock"/> and retires the ones that finished.</summary>
        public void Advance(float clock)
        {
            now = clock;
            for (int i = playing.Count - 1; i >= 0; i--)
            {
                if (!Pose(playing[i], clock))
                {
                    Retire(playing[i].Renderer);
                    playing.RemoveAt(i);
                }
            }
        }

        /// <summary>Drops every effect, for a replay or a new fight.</summary>
        public void Clear()
        {
            foreach (Playing effect in playing)
            {
                Retire(effect.Renderer);
            }

            playing.Clear();
        }

        private bool TryTake(string effectName, out EffectEntry entry)
        {
            entry = null;
            return library != null && library.TryGet(effectName, out entry) && entry.Frames != null && entry.Frames.Length > 0;
        }

        private void Add(Playing effect)
        {
            SpriteRenderer pictureRenderer = spare.Count > 0 ? spare.Pop() : CreateRenderer();
            effect.Renderer = pictureRenderer;
            EffectTiming.Face(effect.Entry.Facing, effect.Source, effect.To, out bool mirror, out float degrees);
            pictureRenderer.flipX = mirror;
            pictureRenderer.color = effect.Tint;
            pictureRenderer.transform.rotation = Quaternion.Euler(0f, 0f, degrees);
            pictureRenderer.enabled = false;
            pictureRenderer.gameObject.SetActive(true);
            playing.Add(effect);
        }

        /// <summary>Poses one effect for <paramref name="clock"/>; false once it is over.</summary>
        private bool Pose(Playing effect, float clock)
        {
            EffectEntry entry = effect.Entry;
            float elapsed = clock - effect.Start;
            if (effect.IsStopped || (effect.IsFlight && elapsed >= effect.Seconds))
            {
                return false;
            }

            if (elapsed < 0f)
            {
                effect.Renderer.enabled = false;
                return true;
            }

            bool loops = entry.Loop || effect.IsFlight;
            int frame = EffectTiming.FrameAt(elapsed, entry.FramesPerSecond, entry.Frames.Length, loops);
            if (frame == EffectTiming.FINISHED)
            {
                return false;
            }

            Sprite sprite = entry.Frames[frame];
            Vector3 position = effect.IsFlight ? Vector3.Lerp(effect.From, effect.To, elapsed / effect.Seconds) : effect.Follows != null ? effect.Follows.Position : effect.From;
            position += (Vector3)entry.Offset;
            SpriteRenderer pictureRenderer = effect.Renderer;
            pictureRenderer.sprite = sprite;
            pictureRenderer.enabled = true;
            pictureRenderer.sortingOrder = entry.BehindUnits ? GROUND_SORTING_ORDER : frontSortingOrder;
            float scale = entry.Size * effect.SizeScale / sprite.bounds.size.x;
            pictureRenderer.transform.position = position;
            pictureRenderer.transform.localScale = new Vector3(scale, scale, 1f);
            return true;
        }

        private SpriteRenderer CreateRenderer()
        {
            var picture = new GameObject("Effect");
            picture.transform.SetParent(transform, false);
            return picture.AddComponent<SpriteRenderer>();
        }

        private void Retire(SpriteRenderer pictureRenderer)
        {
            pictureRenderer.gameObject.SetActive(false);
            spare.Push(pictureRenderer);
        }

        private sealed class Playing
        {
            public Playing(EffectEntry entry, Vector3 from, Vector3 to, Vector3 source, float start, float seconds, float sizeScale, Color tint, UnitView follows, int handle)
            {
                Entry = entry;
                From = from;
                To = to;
                Source = source;
                Start = start;
                Seconds = seconds;
                SizeScale = sizeScale;
                Tint = tint;
                Follows = follows;
                Handle = handle;
            }

            public EffectEntry Entry { get; }
            public Vector3 From { get; }
            public Vector3 To { get; }
            public Vector3 Source { get; }
            public float Start { get; }
            public float Seconds { get; }
            public float SizeScale { get; }
            public Color Tint { get; }
            public UnitView Follows { get; }
            public int Handle { get; }
            public SpriteRenderer Renderer { get; set; }
            public bool IsStopped { get; set; }

            /// <summary>A projectile: it moves from <see cref="From"/> to <see cref="To"/> over <see cref="Seconds"/>.</summary>
            public bool IsFlight => Seconds > 0f;
        }
    }
}
