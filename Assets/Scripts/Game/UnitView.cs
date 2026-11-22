using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// One unit on the board. It owns the unit's look and its little animations (slide, leap, lunge, cast pulse,
    /// fade-out, status markers). All times are playback-clock seconds, so the speed buttons scale them together.
    /// </summary>
    public sealed class UnitView : MonoBehaviour
    {
        public const int BODY_SORTING_ORDER = 100;
        private const int SORTING_STEPS_PER_CELL = 10;

        [Header("Parts")]
        [SerializeField, Tooltip("The unit's body sprite. Its scale in the prefab is the unit's resting size.")]
        private SpriteRenderer body;

        [SerializeField, Tooltip("Ring at the unit's feet, shown while it is rooted.")]
        private SpriteRenderer rootRing;

        [SerializeField, Tooltip("The bars and stars above the unit.")]
        private UnitBars bars;

        [Header("Attack and cast")]
        [SerializeField, Min(0f), Tooltip("How far a melee unit lunges toward its target, in cells.")]
        private float lungeDistance = 0.2f;

        [SerializeField, Min(0.01f), Tooltip("Seconds a lunge takes, out and back, at 1x speed.")]
        private float lungeSeconds = 0.2f;

        [SerializeField, Min(1f), Tooltip("How much bigger the body gets at the peak of the cast pulse (1.25 is 25 percent).")]
        private float castPulseScale = 1.25f;

        [SerializeField, Min(0.01f), Tooltip("Seconds the cast pulse takes, out and back, at 1x speed.")]
        private float castPulseSeconds = 0.25f;

        [Header("Leap")]
        [SerializeField, Min(0.01f), Tooltip("Seconds a leap takes from take-off to landing at 1x speed.")]
        private float leapSeconds = 0.4f;

        [SerializeField, Min(0f), Tooltip("How high a leap rises at its peak, in cells.")]
        private float leapArcHeight = 0.8f;

        [Header("Death")]
        [SerializeField, Min(0.01f), Tooltip("Seconds a dying unit takes to fade out and shrink at 1x speed.")]
        private float fadeSeconds = 0.4f;

        [SerializeField, Range(0f, 1f), Tooltip("The size a dying unit shrinks to, as a share of its resting size.")]
        private float fadeEndScale = 0.3f;

        [Header("Status")]
        [SerializeField, Tooltip("The colour a stunned unit is tinted toward.")]
        private Color stunColor = new Color(0.5f, 0.5f, 0.5f, 1f);

        [SerializeField, Range(0f, 1f), Tooltip("How far toward the stun colour a stunned unit is tinted (1 is fully grey).")]
        private float stunTintAmount = 0.75f;

        private UnitDisplayState state;
        private Color teamColor;
        private Vector3 bodyRestScale;
        private bool isStunned;
        private bool isRooted;
        private bool isDying;
        private bool isFinished;
        private float deathStart;

        private Vector3 moveFrom;
        private Vector3 moveTo;
        private float moveStart;
        private float moveSeconds;
        private float moveArcHeight;

        private Vector3 lungeDirection;
        private float lungeStart = float.NegativeInfinity;
        private float pulseStart = float.NegativeInfinity;

        public Vector3 Position => transform.position;
        public Color TeamColor => teamColor;

        /// <summary>The time the unit lands from a leap; hits it deals before then wait for it.</summary>
        public float AirborneUntil { get; private set; } = float.NegativeInfinity;

        /// <summary>The time the last hit on this unit lands; its death waits for it.</summary>
        public float HitLandsAt { get; private set; } = float.NegativeInfinity;

        /// <param name="maxMana">The mana needed to cast, or 0 for a unit with no ability (no mana bar).</param>
        public void Initialize(Sprite sprite, Color color, int starLevel, int maxHp, int maxMana)
        {
            teamColor = color;
            bodyRestScale = body.transform.localScale;
            body.sprite = sprite;
            state = new UnitDisplayState(maxHp, maxMana);
            bars.Initialize(starLevel, maxHp, maxMana);
            rootRing.enabled = false;
            moveTo = moveFrom = transform.position;
            RefreshColor();
            bars.Refresh(state);
        }

        /// <summary>Applies an attack, damage, heal or cast to the shown HP and mana.</summary>
        public void ApplyToDisplay(BattleEvent battleEvent)
        {
            state.Apply(battleEvent);
            bars.Refresh(state);
        }

        public void NoteIncomingHit(float landTime)
        {
            HitLandsAt = Mathf.Max(HitLandsAt, landTime);
        }

        public void SlideTo(Vector3 destination, float startTime, float seconds)
        {
            StartMove(destination, startTime, seconds, 0f);
        }

        public void LeapTo(Vector3 destination, float startTime)
        {
            StartMove(destination, startTime, leapSeconds, leapArcHeight);
            AirborneUntil = startTime + leapSeconds;
        }

        public void Lunge(Vector3 towardPosition, float startTime)
        {
            Vector3 direction = towardPosition - transform.position;
            lungeDirection = direction.sqrMagnitude > 0f ? direction.normalized : Vector3.up;
            lungeStart = startTime;
        }

        public void PulseCast(float startTime)
        {
            pulseStart = startTime;
        }

        public void SetStatus(StatusKind kind, bool active)
        {
            if (kind == StatusKind.Stun)
            {
                isStunned = active;
                RefreshColor();
            }
            else
            {
                isRooted = active;
                rootRing.enabled = active && !isDying;
            }
        }

        public void Die(float startTime)
        {
            isDying = true;
            deathStart = startTime;
            rootRing.enabled = false;
            bars.gameObject.SetActive(false);
        }

        /// <summary>Poses the unit for playback time <paramref name="now"/>.</summary>
        public void Advance(float now)
        {
            if (isFinished)
            {
                return;
            }

            transform.position = PositionAt(now) + LungeOffsetAt(now);
            body.transform.localScale = bodyRestScale * (PulseScaleAt(now) * FadeScaleAt(now));
            UpdateSorting();
            UpdateFade(now);
        }

        private void StartMove(Vector3 destination, float startTime, float seconds, float arcHeight)
        {
            moveFrom = PositionAt(startTime);
            moveTo = destination;
            moveStart = startTime;
            moveSeconds = seconds;
            moveArcHeight = arcHeight;
        }

        private Vector3 PositionAt(float now)
        {
            if (moveSeconds <= 0f)
            {
                return moveTo;
            }

            float progress = Mathf.Clamp01((now - moveStart) / moveSeconds);
            Vector3 position = Vector3.Lerp(moveFrom, moveTo, progress);
            position.y += Mathf.Sin(progress * Mathf.PI) * moveArcHeight;
            return position;
        }

        private Vector3 LungeOffsetAt(float now)
        {
            float progress = (now - lungeStart) / lungeSeconds;
            if (progress < 0f || progress > 1f)
            {
                return Vector3.zero;
            }

            return lungeDirection * (Mathf.Sin(progress * Mathf.PI) * lungeDistance);
        }

        private float PulseScaleAt(float now)
        {
            float progress = (now - pulseStart) / castPulseSeconds;
            if (progress < 0f || progress > 1f)
            {
                return 1f;
            }

            return 1f + (castPulseScale - 1f) * Mathf.Sin(progress * Mathf.PI);
        }

        private float FadeScaleAt(float now)
        {
            return isDying ? Mathf.Lerp(1f, fadeEndScale, FadeProgress(now)) : 1f;
        }

        private float FadeProgress(float now)
        {
            return Mathf.Clamp01((now - deathStart) / fadeSeconds);
        }

        private void UpdateFade(float now)
        {
            if (!isDying)
            {
                return;
            }

            float progress = FadeProgress(now);
            Color color = body.color;
            color.a = 1f - progress;
            body.color = color;

            if (progress >= 1f)
            {
                isFinished = true;
                gameObject.SetActive(false);
            }
        }

        /// <summary>Units lower on the screen draw in front, and a dying unit draws behind the living.</summary>
        private void UpdateSorting()
        {
            int order = BODY_SORTING_ORDER - Mathf.RoundToInt(transform.position.y * SORTING_STEPS_PER_CELL);
            body.sortingOrder = isDying ? order - SORTING_STEPS_PER_CELL * 2 : order;
            rootRing.sortingOrder = body.sortingOrder - 1;
        }

        private void RefreshColor()
        {
            body.color = isStunned ? Color.Lerp(teamColor, stunColor, stunTintAmount) : teamColor;
        }
    }
}
