using UnityEngine;

namespace Autobattler
{
    /// <summary>The length of the clip an Animator state plays and the moment its hit lands, measured from the clip itself.</summary>
    public readonly struct ClipTiming
    {
        public ClipTiming(int stateId, float length, float hitTime)
        {
            StateId = stateId;
            Length = length;
            HitTime = hitTime;
        }

        public int StateId { get; }
        public float Length { get; }
        public float HitTime { get; }

        /// <summary>Whether the Animator has the state and it plays a clip with some length.</summary>
        public bool Exists => Length > 0f;

        /// <summary><paramref name="seconds"/> held between the clip's start and just short of its end, so a looping clip does not wrap.</summary>
        public float Clamp(float seconds)
        {
            return Mathf.Clamp(seconds, 0f, Mathf.Max(0f, Length - ActionClipTime.END_MARGIN));
        }

        /// <summary><paramref name="seconds"/> wrapped around the clip's length, for a clip that repeats (idle, walk).</summary>
        public float Loop(float seconds)
        {
            return Exists ? Mathf.Repeat(seconds, Length) : 0f;
        }

        /// <summary>
        /// Measures the clip that state <paramref name="stateId"/> plays: its length and the time of its
        /// <paramref name="hitEventName"/> event, else of its first unnamed event (the monster packs mark their strike
        /// that way), else <paramref name="fallbackHitFraction"/> of its length.
        /// It leaves the Animator in that state at its start; pose it again afterwards.
        /// </summary>
        public static ClipTiming Measure(Animator animator, int stateId, string hitEventName, float fallbackHitFraction)
        {
            if (animator == null || !animator.HasState(0, stateId))
            {
                return default;
            }

            animator.Play(stateId, 0, 0f);
            animator.Update(0f);
            AnimatorClipInfo[] clips = animator.GetCurrentAnimatorClipInfo(0);
            if (clips.Length == 0 || clips[0].clip == null)
            {
                return default;
            }

            AnimationClip clip = clips[0].clip;
            float hitTime = EventTime(clip, hitEventName);
            if (hitTime < 0f)
            {
                hitTime = EventTime(clip, string.Empty);
            }

            if (hitTime < 0f)
            {
                hitTime = clip.length * fallbackHitFraction;
            }

            return new ClipTiming(stateId, clip.length, hitTime);
        }

        /// <summary>The time of <paramref name="clip"/>'s first event calling <paramref name="functionName"/>, or -1 when it has none.</summary>
        private static float EventTime(AnimationClip clip, string functionName)
        {
            foreach (AnimationEvent clipEvent in clip.events)
            {
                if (clipEvent.functionName == functionName)
                {
                    return clipEvent.time;
                }
            }

            return -1f;
        }
    }
}
