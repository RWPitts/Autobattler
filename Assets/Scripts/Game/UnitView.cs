using System.Collections.Generic;
using Autobattler.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace Autobattler
{
    /// <summary>
    /// One unit on the board. It owns the unit's look and its body animations: slide, leap, lunge, wind-up squash,
    /// cast pulse and glow, hit flash and knockback, collapse and fade-out, and the status markers. All times are
    /// playback-clock seconds, so the speed buttons scale them together and a hit-stop freezes them. In fights a
    /// character's Animator is posed by hand each frame from the playback clock: dying, then an attack or cast, then
    /// walking, then idle.
    /// </summary>
    public sealed class UnitView : MonoBehaviour
    {
        public const int BODY_SORTING_ORDER = 100;
        private const int SORTING_STEPS_PER_CELL = 10;

        private static readonly int FLASH_AMOUNT_ID = Shader.PropertyToID("_FlashAmount");
        private static readonly int FLASH_COLOR_ID = Shader.PropertyToID("_FlashColor");
        private static readonly int IDLE_STATE_ID = Animator.StringToHash("Idle");
        private static readonly int WALK_STATE_ID = Animator.StringToHash("Walk");
        private static readonly int ATTACK_STATE_ID = Animator.StringToHash("Attack");
        private static readonly int SKILL_STATE_ID = Animator.StringToHash("Skill");
        private static readonly int DEAD_STATE_ID = Animator.StringToHash("Dead1");
        private static readonly int FALLBACK_DEAD_STATE_ID = Animator.StringToHash("Dead");
        private const string ATTACK_HIT_EVENT = "OnAttackHit";
        private const string SKILL_HIT_EVENT = "OnSkillHit";

        [Header("Parts")]
        [SerializeField, Tooltip("The unit's body sprite. Its scale in the prefab is the unit's resting size. It needs a material with a Flash Amount property.")]
        private SpriteRenderer body;

        private Transform visualRoot;
        private Animator characterAnimator;
        private int deadStateId = DEAD_STATE_ID;
        private bool followsPlaybackClock;
        private ClipTiming idleClip;
        private ClipTiming walkClip;
        private ClipTiming deadClip;
        private ClipTiming attackClip;
        private ClipTiming skillClip;
        private readonly ActionTrack actionTrack = new ActionTrack();
        private SpriteRenderer ownShot;
        private Vector3 ownShotScale;
        private SpriteRenderer[] characterRenderers = System.Array.Empty<SpriteRenderer>();
        private Color[] characterBaseColors = System.Array.Empty<Color>();
        private int[] characterSortingOffsets = System.Array.Empty<int>();
        private SortingGroup[] characterSortingGroups = System.Array.Empty<SortingGroup>();
        private int[] characterSortingGroupOffsets = System.Array.Empty<int>();
        private bool isMoving;
        private Vector3 visualRestScale;
        private Vector3 visualRestPosition;
        private Sprite portraitSprite;
        private SpriteRenderer promotionPart;
        private Sprite promotionSprite;

        [SerializeField, Tooltip("Ring at the unit's feet, shown while it is rooted.")]
        private SpriteRenderer rootRing;

        [SerializeField, Tooltip("Soft glow behind the body that flares when the unit casts.")]
        private SpriteRenderer glow;

        [SerializeField, Tooltip("Soft ground shadow below the unit. It stays on the ground when the unit leaps.")]
        private SpriteRenderer contactShadow;

        [SerializeField, Range(0f, 1f), Tooltip("Opacity multiplier for a hovering unit's ground shadow.")]
        private float floatingShadowOpacity = 0.62f;

        [SerializeField, Min(1f), Tooltip("Horizontal size multiplier for a hovering unit's ground shadow.")]
        private float floatingShadowWidth = 1.18f;

        [SerializeField, Tooltip("The rank badge and bars along the bottom of the unit's cell.")]
        private UnitBars bars;

        [SerializeField, Range(0.1f, 1f), Tooltip("Scale applied to enemy body sprites that do not have a character prefab.")]
        private float enemyBodySpriteScale = 0.9f;

        [Header("Attack")]
        [SerializeField, Min(0f), Tooltip("Playback-clock seconds a character's attack or cast animation plays on after its hit moment (the bow's release, the blow, the spell) before it returns to idle.")]
        private float followThroughSeconds = 0.3f;

        [SerializeField, Min(0f), Tooltip("When a character's next attack or cast starts within this many playback-clock seconds of its last one's follow-through ending, it holds the last pose instead of flashing back to idle.")]
        private float holdBetweenActionsSeconds = 0.25f;

        [SerializeField, Range(0f, 1f), Tooltip("Where the hit moment sits in an attack or skill clip with neither its hit event nor an unnamed event marking the strike, as a share of the clip's length.")]
        private float fallbackHitFraction = 0.55f;

        [SerializeField, Min(0f), Tooltip("How far a melee unit lunges toward its target, in cells.")]
        private float lungeDistance = 0.2f;

        [SerializeField, Min(0.01f), Tooltip("Seconds a lunge takes, out and back, at 1x speed.")]
        private float lungeSeconds = 0.2f;

        [SerializeField, Range(0f, 0.5f), Tooltip("How much the body squashes at the start of an attack: wider and shorter by this share (0.18 is 18 percent).")]
        private float windUpSquash = 0.18f;

        [SerializeField, Min(0.01f), Tooltip("Seconds the wind-up squash takes, down and back, at 1x speed.")]
        private float windUpSeconds = 0.12f;

        [Header("Cast")]
        [SerializeField, Min(1f), Tooltip("How much bigger the body gets at the peak of the cast pulse (1.25 is 25 percent).")]
        private float castPulseScale = 1.25f;

        [SerializeField, Min(0.01f), Tooltip("Seconds the cast pulse takes, out and back, at 1x speed.")]
        private float castPulseSeconds = 0.25f;

        [SerializeField, Min(0.01f), Tooltip("Seconds the cast glow takes to grow and fade out, at 1x speed.")]
        private float glowSeconds = 0.45f;

        [SerializeField, Range(0f, 1f), Tooltip("How bright the glow is when a cast starts.")]
        private float glowAlpha = 0.8f;

        [SerializeField, Min(0.1f), Tooltip("Size of the glow at the start of a cast, in cells.")]
        private float glowStartSize = 0.9f;

        [SerializeField, Min(0.1f), Tooltip("Size of the glow when it has faded out, in cells.")]
        private float glowEndSize = 1.8f;

        [Header("Hit")]
        [SerializeField, Min(0.01f), Tooltip("Seconds the white flash takes to fade, at 1x speed.")]
        private float flashSeconds = 0.15f;

        [SerializeField, Range(0f, 1f), Tooltip("Flash strength on a critical hit, backstab, execute or spell impact.")]
        private float flashStrength = 1f;

        [SerializeField, Range(0f, 1f), Tooltip("Flash strength on routine hits, below the strength of major impacts.")]
        private float routineFlashStrength = 0.42f;

        [SerializeField, Tooltip("The colour the body flashes when a backstab hits it, instead of white.")]
        private Color backstabFlashColor = new Color(1f, 0.25f, 0.45f, 1f);

        [SerializeField, Min(0f), Tooltip("How far a hit unit is nudged away from its attacker, in cells.")]
        private float knockbackDistance = 0.08f;

        [SerializeField, Min(0.01f), Tooltip("Seconds the knockback nudge takes, out and back, at 1x speed.")]
        private float knockbackSeconds = 0.1f;

        [Header("Leap")]
        [SerializeField, Min(0.01f), Tooltip("Seconds a leap takes from take-off to landing at 1x speed.")]
        private float leapSeconds = 0.4f;

        [SerializeField, Min(0f), Tooltip("How high a leap rises at its peak, in cells.")]
        private float leapArcHeight = 0.8f;

        [Header("Death")]
        [SerializeField, Min(0.01f), Tooltip("Seconds a dying plain-shape unit (no death clip) takes to collapse and fade out at 1x speed.")]
        private float fadeSeconds = 0.4f;

        [SerializeField, Min(0.01f), Tooltip("Seconds a dying character takes at 1x speed: its whole death clip (the fall, then its own ghost and fade) plays through in this time, then it is gone.")]
        private float characterDeathSeconds = 0.8f;

        [SerializeField, Min(0f), Tooltip("How wide a dying unit gets as it collapses, as a multiple of its resting width.")]
        private float collapseWidth = 1.3f;

        [SerializeField, Range(0f, 1f), Tooltip("How tall a dying unit stays as it collapses, as a share of its resting height.")]
        private float collapseHeight = 0.15f;

        [Header("Charge and grow")]
        [SerializeField, Range(0f, 1f), Tooltip("How much a unit stretches along its charge at the middle of each charge step: wider and flatter by this share (0.3 is 30 percent).")]
        private float dashStretch = 0.3f;

        [SerializeField, Min(0.01f), Tooltip("Seconds a unit grown during the fight (a treant) takes to grow to full size, at 1x speed.")]
        private float growSeconds = 0.5f;

        [SerializeField, Min(1f), Tooltip("How much bigger a growing unit gets before it settles to full size (1.15 is 15 percent).")]
        private float growOvershoot = 1.15f;

        [Header("Blink")]
        [SerializeField, Min(0.01f), Tooltip("Seconds a blinking unit takes to shrink out of sight on the cell it leaves, at 1x speed.")]
        private float blinkOutSeconds = 0.12f;

        [SerializeField, Min(0.01f), Tooltip("Seconds a blinking unit takes to grow back in on its new cell, at 1x speed.")]
        private float blinkInSeconds = 0.25f;

        [Header("Status")]
        [SerializeField, Tooltip("The colour a stunned unit is tinted toward.")]
        private Color stunColor = new Color(0.5f, 0.5f, 0.5f, 1f);

        [SerializeField, Range(0f, 1f), Tooltip("How far toward the stun colour a stunned unit is tinted (1 is fully grey).")]
        private float stunTintAmount = 0.75f;

        [SerializeField, Tooltip("The colour a frozen unit is tinted toward.")]
        private Color freezeColor = new Color(0.4f, 0.85f, 1f, 1f);

        [SerializeField, Range(0f, 1f), Tooltip("How far toward the ice colour a frozen unit is tinted (1 is fully icy).")]
        private float freezeTintAmount = 0.8f;

        [SerializeField, Tooltip("The colour a hexed unit is tinted toward.")]
        private Color hexColor = new Color(0.7f, 0.3f, 1f, 1f);

        [SerializeField, Range(0f, 1f), Tooltip("How far toward the hex colour a hexed unit is tinted (1 is fully purple).")]
        private float hexTintAmount = 0.5f;

        [SerializeField, Tooltip("The colour a poisoned unit is tinted toward.")]
        private Color poisonColor = new Color(0.4f, 0.9f, 0.2f, 1f);

        [SerializeField, Range(0f, 1f), Tooltip("How far toward the poison colour a poisoned unit is tinted (1 is fully green).")]
        private float poisonTintAmount = 0.45f;

        [SerializeField, Tooltip("The colour a cursed unit is tinted toward.")]
        private Color curseColor = new Color(0.55f, 0.2f, 0.75f, 1f);

        [SerializeField, Range(0f, 1f), Tooltip("How far toward the curse colour a cursed unit is tinted (1 is fully purple).")]
        private float curseTintAmount = 0.35f;

        [Header("Burning")]
        [SerializeField, Tooltip("The colour a Burning unit is tinted toward: amber, so it reads apart from a raging unit's red.")]
        private Color burnColor = new Color(1f, 0.72f, 0.15f, 1f);

        [SerializeField, Range(0f, 1f), Tooltip("How far toward the burn colour a Burning unit is tinted (1 is fully orange).")]
        private float burnTintAmount = 0.35f;

        [Header("Rage")]
        [SerializeField, Tooltip("The colour a raging unit is tinted toward.")]
        private Color rageColor = new Color(1f, 0.25f, 0.2f, 1f);

        [SerializeField, Range(0f, 1f), Tooltip("How far toward the rage colour a raging unit is tinted (1 is fully red).")]
        private float rageTintAmount = 0.45f;

        private UnitDisplayState state;
        private Vector3 shadowRestPosition;
        private Color shadowRestColor;
        private int maxHp;
        private int maxMana;
        private Color teamColor;
        private Color homeTeamColor;
        private Vector3 startPosition;
        private Vector3 bodyRestScale;
        private Vector3 bodyRestPosition;
        private MaterialPropertyBlock flashBlock;
        private float shownFlash = -1f;
        private float activeFlashStrength;
        private Color flashColor = Color.white;
        private Color shownFlashColor = Color.white;
        private bool isStunned;
        private bool isFrozen;
        private bool isHexed;
        private bool isPoisoned;
        private bool isCursed;
        private bool isRaging;
        private bool isBurning;
        private bool isRooted;
        private bool isDominated;
        private bool isDying;
        private bool isFinished;
        private bool startsHidden;
        private float deathStart;

        private Vector3 moveFrom;
        private Vector3 moveTo;
        private float moveStart;
        private float moveSeconds;
        private float moveArcHeight;
        private bool moveSnaps;

        private TimedEffect lunge;
        private TimedEffect windUp;
        private TimedEffect pulse;
        private TimedEffect glowEffect;
        private TimedEffect flash;
        private TimedEffect knockback;
        private TimedEffect dash;
        private TimedEffect grow;
        private TimedEffect blinkOut;
        private Vector3 lungeDirection;
        private Vector3 knockbackDirection;
        private float spawnFacing = 1f;
        private float facing = 1f;

        public Vector3 Position => transform.position;
        public Color TeamColor => teamColor;
        public Sprite BodySprite => body.sprite;
        public Sprite PortraitSprite => portraitSprite != null ? portraitSprite : body.sprite;

        /// <summary>The unit's own shot (a bow unit's arrow), or null when it has none and fires the plain dot.</summary>
        /// <summary>Whether the character has a Skill clip to play on its casts; without one a cast only pulses and glows.</summary>
        public bool HasCastAnimation => skillClip.Exists;

        public Sprite ShotSprite => ownShot != null ? ownShot.sprite : null;

        /// <summary>The world scale of the unit's own shot, as it sits in the character's hand.</summary>
        public Vector3 ShotScale => ownShotScale;

        /// <summary>Where the unit's shot leaves from: its own arrow in hand, or else the unit's position.</summary>
        public Vector3 ShotOrigin => ownShot != null ? ownShot.transform.position : transform.position;

        /// <summary>The tint for this unit's UI icon: a character keeps its own colours, a plain shape takes the team colour.</summary>
        public Color IconTint => visualRoot != null && visualRoot != body.transform ? Color.white : teamColor;

        /// <summary>Whether the unit is still standing on the board: not dying and not gone.</summary>
        public bool IsOnField => gameObject.activeInHierarchy && !isDying;

        /// <summary>Whether the unit fights for another side right now (Dominate).</summary>
        public bool IsDominated => isDominated;

        /// <summary>The playback time the unit's current slide or leap ends, or a blinking unit appears on its new cell.</summary>
        public float MoveEndsAt => moveStart + moveSeconds;

        /// <summary>The time the unit lands from a leap; hits it deals before then wait for it.</summary>
        public float AirborneUntil { get; private set; } = float.NegativeInfinity;

        /// <summary>The time the last hit on this unit lands; its death waits for it.</summary>
        public float HitLandsAt { get; private set; } = float.NegativeInfinity;

        /// <param name="maxMana">The mana needed to cast, or 0 for a unit with no ability (no mana bar).</param>
        public void Initialize(Sprite sprite, Color color, int rank, int maxHp, int maxMana, CharacterLook character = default, bool facesLeft = false, Sprite portraitSprite = null)
        {
            teamColor = color;
            homeTeamColor = color;
            this.maxHp = maxHp;
            this.maxMana = maxMana;
            startPosition = transform.position;
            spawnFacing = facesLeft ? -1f : 1f;
            body.sprite = sprite;
            this.portraitSprite = portraitSprite;
            if (contactShadow != null)
            {
                shadowRestPosition = contactShadow.transform.localPosition;
                shadowRestColor = contactShadow.color;
                if (character.FloatsAboveGround)
                {
                    Vector3 scale = contactShadow.transform.localScale;
                    scale.x *= floatingShadowWidth;
                    contactShadow.transform.localScale = scale;
                    shadowRestColor.a *= floatingShadowOpacity;
                }
            }

            if (character.Prefab != null)
            {
                GameObject characterObject = Instantiate(character.Prefab, transform);
                characterObject.name = "Character";
                visualRoot = characterObject.transform;
                visualRestScale = visualRoot.localScale * character.Scale;
                visualRestPosition = visualRoot.localPosition;
                bool isTurned = facesLeft != character.ArtFacesLeft;
                visualRoot.localScale = new Vector3(Mathf.Abs(visualRestScale.x) * (isTurned ? -1f : 1f), visualRestScale.y, visualRestScale.z);
                characterAnimator = characterObject.GetComponentInChildren<Animator>();
                deadStateId = DeadStateOf(characterAnimator);
                ownShot = BowArrow.Find(visualRoot);
                ownShotScale = ownShot != null ? Abs(ownShot.transform.lossyScale) : Vector3.one;
                if (characterAnimator != null)
                {
                    // The board times every hit itself; the packs' clip events (some with no function) would only log errors.
                    characterAnimator.fireEvents = false;
                }
                characterRenderers = characterObject.GetComponentsInChildren<SpriteRenderer>(true);
                if (character.PromotionSprite != null)
                {
                    promotionPart = System.Array.Find(characterRenderers, renderer => renderer.name == character.PromotionPartName);
                    promotionSprite = character.PromotionSprite;
                }

                characterSortingGroups = characterObject.GetComponentsInChildren<SortingGroup>(true);
                characterBaseColors = new Color[characterRenderers.Length];
                characterSortingOffsets = new int[characterRenderers.Length];
                int baseSortingOrder = characterRenderers.Length > 0 ? characterRenderers[0].sortingOrder : 0;
                for (int i = 0; i < characterRenderers.Length; i++)
                {
                    characterBaseColors[i] = characterRenderers[i].color;
                    characterSortingOffsets[i] = characterRenderers[i].sortingOrder - baseSortingOrder;
                    characterRenderers[i].sharedMaterial = body.sharedMaterial;
                }
                characterSortingGroupOffsets = new int[characterSortingGroups.Length];
                int baseSortingGroupOrder = characterSortingGroups.Length > 0 ? characterSortingGroups[0].sortingOrder : 0;
                for (int i = 0; i < characterSortingGroups.Length; i++)
                {
                    characterSortingGroupOffsets[i] = characterSortingGroups[i].sortingOrder - baseSortingGroupOrder;
                }
                body.enabled = false;
            }
            else
            {
                visualRoot = body.transform;
                float bodyScale = facesLeft ? enemyBodySpriteScale : 1f;
                visualRestScale = visualRoot.localScale * bodyScale;
                visualRestScale.x *= facesLeft ? -1f : 1f;
                visualRoot.localScale = visualRestScale;
                visualRestPosition = facesLeft ? Vector3.zero : visualRoot.localPosition;
                visualRoot.localPosition = visualRestPosition;
                characterAnimator = null;
                ownShot = null;
                characterRenderers = System.Array.Empty<SpriteRenderer>();
                characterBaseColors = System.Array.Empty<Color>();
                characterSortingOffsets = System.Array.Empty<int>();
                characterSortingGroups = System.Array.Empty<SortingGroup>();
                characterSortingGroupOffsets = System.Array.Empty<int>();
                body.enabled = true;
            }
            bodyRestScale = visualRoot.localScale;
            bodyRestPosition = visualRoot.localPosition;
            shownFlash = -1f;
            bars.Initialize(rank, maxHp, maxMana);
            ResetToStart();
        }

        /// <summary>
        /// The character's animation follows the playback time given to <see cref="Advance"/> (speed buttons and
        /// hit-stops included) instead of real time. Battles call it; the prep board leaves it on real time.
        /// </summary>
        public void FollowPlaybackClock()
        {
            followsPlaybackClock = true;
            if (characterAnimator == null)
            {
                return;
            }

            idleClip = ClipTiming.Measure(characterAnimator, IDLE_STATE_ID, null, 0f);
            walkClip = ClipTiming.Measure(characterAnimator, WALK_STATE_ID, null, 0f);
            deadClip = ClipTiming.Measure(characterAnimator, deadStateId, null, 0f);
            attackClip = ClipTiming.Measure(characterAnimator, ATTACK_STATE_ID, ATTACK_HIT_EVENT, fallbackHitFraction);
            skillClip = ClipTiming.Measure(characterAnimator, SKILL_STATE_ID, SKILL_HIT_EVENT, fallbackHitFraction);

            // A disabled Animator holds whatever pose it is given: PoseAnimation sets it from the playback clock each frame.
            characterAnimator.enabled = false;
            PoseCharacter(0f);
        }

        /// <summary>Puts the unit back on its starting cell with full HP, no mana, no status and no running animation, ready to replay the fight.</summary>
        public void ResetToStart()
        {
            state = new UnitDisplayState(maxHp, maxMana);
            isStunned = false;
            isFrozen = false;
            isHexed = false;
            isPoisoned = false;
            isCursed = false;
            isRaging = false;
            isBurning = false;
            isRooted = false;
            isDying = false;
            isFinished = false;
            isDominated = false;
            teamColor = homeTeamColor;
            lunge.Cancel();
            windUp.Cancel();
            pulse.Cancel();
            glowEffect.Cancel();
            flash.Cancel();
            knockback.Cancel();
            dash.Cancel();
            grow.Cancel();
            blinkOut.Cancel();
            AirborneUntil = float.NegativeInfinity;
            HitLandsAt = float.NegativeInfinity;
            moveFrom = moveTo = startPosition;
            moveSeconds = 0f;
            moveSnaps = false;
            isMoving = false;
            facing = spawnFacing;
            actionTrack.Clear();

            gameObject.SetActive(!startsHidden);
            bars.gameObject.SetActive(true);
            bars.Refresh(state);
            rootRing.enabled = false;
            glow.enabled = false;
            UpdateContactShadow(0f);
            transform.position = startPosition;
            visualRoot.localScale = bodyRestScale;
            visualRoot.localPosition = bodyRestPosition;
            PlayAnimation(IDLE_STATE_ID);
            RefreshColor();
            SetFlash(0f);
            PoseCharacter(0f);
        }

        /// <summary>Applies an attack, damage, heal or cast to the shown HP and mana.</summary>
        public void ApplyToDisplay(BattleEvent battleEvent)
        {
            state.Apply(battleEvent);
            bars.Refresh(state);
        }

        /// <summary>Shows a new rank on the badge.</summary>
        public void ShowRank(int rank)
        {
            bars.ShowRank(rank);
        }

        /// <summary>The rank badge pops (the prep screen's rank-up feedback), on real time.</summary>
        public void PopRank(float seconds, float overshoot)
        {
            bars.PopRank(seconds, overshoot);
        }

        /// <summary>The gear pip at <paramref name="index"/> pops (the prep screen's equip feedback), on real time.</summary>
        public void PopGearPip(int index, float seconds, float overshoot)
        {
            bars.PopGearPip(index, seconds, overshoot);
        }

        /// <summary>Shows the unit's gear slots as pips beside the rank badge (prep only): a filled pip per worn piece, in its kind's colour.</summary>
        public void ShowGearPips(int slots, IReadOnlyList<GearKind> worn)
        {
            bars.ShowGearPips(slots, worn);
        }

        public void SetBarsHovered(bool isHovered)
        {
            bars.SetHovered(isHovered);
        }

        /// <summary>A unit grown during the fight waits out of sight (also after a replay) until <see cref="Grow"/>.</summary>
        public void HideUntilGrown()
        {
            startsHidden = true;
            gameObject.SetActive(false);
        }

        /// <summary>The unit appears on <paramref name="position"/> and grows to full size.</summary>
        public void Grow(Vector3 position, float startTime)
        {
            startPosition = position;
            moveFrom = moveTo = position;
            moveSeconds = 0f;
            moveSnaps = false;
            transform.position = position;
            gameObject.SetActive(true);
            grow.Begin(startTime, growSeconds);
        }

        /// <summary>A fallen unit grows back on <paramref name="position"/> (Regrowth): standing again, with its bars, no status tint and its idle pose.</summary>
        public void Regrow(Vector3 position, float startTime)
        {
            isDying = false;
            isFinished = false;
            isStunned = false;
            isFrozen = false;
            isHexed = false;
            isPoisoned = false;
            isCursed = false;
            isRaging = false;
            isBurning = false;
            isRooted = false;
            rootRing.enabled = false;
            bars.gameObject.SetActive(true);
            bars.Refresh(state);
            PlayAnimation(IDLE_STATE_ID);
            RefreshColor();
            Grow(position, startTime);
        }

        /// <summary>The stretch of one step of a charge.</summary>
        public void Dash(float startTime, float seconds)
        {
            dash.Begin(startTime, seconds);
        }

        public void NoteIncomingHit(float landTime)
        {
            HitLandsAt = Mathf.Max(HitLandsAt, landTime);
        }

        public void SlideTo(Vector3 destination, float startTime, float seconds)
        {
            StartMove(destination, startTime, seconds, 0f);
            isMoving = true;
            PlayAnimation(WALK_STATE_ID);
        }

        public void LeapTo(Vector3 destination, float startTime)
        {
            StartMove(destination, startTime, leapSeconds, leapArcHeight);
            isMoving = true;
            PlayAnimation(WALK_STATE_ID);
            AirborneUntil = startTime + leapSeconds;
        }

        /// <summary>
        /// A Blink: the unit shrinks out of sight on <paramref name="origin"/> (the cell it leaves, even when a step there
        /// has not finished showing), then appears on <paramref name="destination"/> and grows back in. It is never in the
        /// air; <see cref="MoveEndsAt"/> is the moment it appears.
        /// </summary>
        public void BlinkTo(Vector3 origin, Vector3 destination, float startTime)
        {
            StartMove(destination, startTime, blinkOutSeconds, 0f);
            moveFrom = origin;
            moveSnaps = true;
            isMoving = false;
            blinkOut.Begin(startTime, blinkOutSeconds);
            grow.Begin(startTime + blinkOutSeconds, blinkInSeconds);
        }

        /// <summary>The unit fights for <paramref name="leader"/>'s side (Dominate): it takes that side's colour and faces that side's enemies.</summary>
        public void ShowSideOf(UnitView leader)
        {
            teamColor = leader.homeTeamColor;
            facing = leader.spawnFacing;
            isDominated = true;
            RefreshColor();
        }

        /// <summary>The unit fights for its own side again: its own colour, facing its own enemies.</summary>
        public void ShowOwnSide()
        {
            teamColor = homeTeamColor;
            facing = spawnFacing;
            isDominated = false;
            RefreshColor();
        }

        /// <summary>The squash that starts every attack, melee or ranged.</summary>
        public void WindUp(float startTime)
        {
            windUp.Begin(startTime, windUpSeconds);
        }

        /// <summary>
        /// The character's attack and cast animations for this fight, each timed so the clip's release or blow comes at
        /// its hit; after the follow-through the unit returns to idle.
        /// </summary>
        public void SetActionWindows(IReadOnlyList<ActionWindow> windows)
        {
            actionTrack.Set(windows);
        }

        /// <summary>The unit turns to face <paramref name="position"/>, unless it is straight above or below; it keeps that facing until turned again.</summary>
        public void FaceToward(Vector3 position)
        {
            facing = UnitFacing.Toward(transform.position.x, position.x, facing);
        }

        public void Lunge(Vector3 towardPosition, float startTime)
        {
            lungeDirection = DirectionTo(towardPosition, Vector3.up);
            lunge.Begin(startTime, lungeSeconds);
        }

        /// <summary>The flash (white, or the backstab colour) and the small nudge away from <paramref name="attackerPosition"/> when a hit lands.</summary>
        public void Hit(Vector3 attackerPosition, float startTime, bool isBackstab = false, bool isMajor = false)
        {
            flashColor = isBackstab ? backstabFlashColor : Color.white;
            activeFlashStrength = isMajor || isBackstab ? flashStrength : routineFlashStrength;
            flash.Begin(startTime, flashSeconds);
            knockbackDirection = -DirectionTo(attackerPosition, Vector3.zero);
            knockback.Begin(startTime, knockbackSeconds);
        }

        public void PulseCast(float startTime)
        {
            pulse.Begin(startTime, castPulseSeconds);
            glowEffect.Begin(startTime, glowSeconds);
        }

        public void SetStatus(StatusKind kind, bool active)
        {
            switch (kind)
            {
                case StatusKind.Stun:
                    isStunned = active;
                    break;
                case StatusKind.Freeze:
                    isFrozen = active;
                    break;
                case StatusKind.Hex:
                    isHexed = active;
                    break;
                case StatusKind.Curse:
                    isCursed = active;
                    break;
                case StatusKind.Wither:
                case StatusKind.Haste:
                case StatusKind.Chill:
                case StatusKind.Charm:
                case StatusKind.SpeedBurst:
                case StatusKind.Stealth:
                case StatusKind.ManaBlock:
                case StatusKind.HoldOn:
                case StatusKind.Taunt:
                case StatusKind.ManaSlow:
                case StatusKind.CleaveSpeed:
                    return;
                default:
                    isRooted = active;
                    rootRing.enabled = active && !isDying;
                    return;
            }

            RefreshColor();
        }

        /// <summary>A poisoned unit is tinted green until the poison wears off.</summary>
        public void SetPoison(bool active)
        {
            isPoisoned = active;
            RefreshColor();
        }

        /// <summary>A Burning unit is tinted orange until the burn ends.</summary>
        public void SetBurning(bool active)
        {
            isBurning = active;
            RefreshColor();
        }

        /// <summary>A raging unit is tinted red while its rage lasts.</summary>
        public void SetRage(bool active)
        {
            isRaging = active;
            RefreshColor();
        }

        /// <summary>The shield and HP the unit shows right now (they follow the events that have been applied).</summary>
        public UnitDisplayState DisplayState => state;

        public void Die(float startTime)
        {
            isDying = true;
            deathStart = startTime;
            isMoving = false;
            isDominated = false;
            teamColor = homeTeamColor;
            RefreshColor();
            PlayAnimation(deadStateId);
            rootRing.enabled = false;
            glow.enabled = false;
            bars.gameObject.SetActive(false);
        }

        /// <summary>Poses the unit for playback time <paramref name="now"/>.</summary>
        public void Advance(float now)
        {
            if (isFinished)
            {
                return;
            }

            transform.position = PositionAt(now) + LungeOffsetAt(now) + KnockbackOffsetAt(now);
            if (isMoving && now >= MoveEndsAt)
            {
                isMoving = false;
                PlayAnimation(IDLE_STATE_ID);
            }
            PoseCharacter(now);
            PoseBody(now);
            UpdateGlow(now);
            UpdateContactShadow(now);
            SetFlash(activeFlashStrength * flash.FadeOut(now));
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
            moveSnaps = false;
        }

        private Vector3 DirectionTo(Vector3 position, Vector3 fallback)
        {
            Vector3 direction = position - transform.position;
            return direction.sqrMagnitude > 0f ? direction.normalized : fallback;
        }

        private Vector3 PositionAt(float now, bool airborne = true)
        {
            if (moveSeconds <= 0f)
            {
                return moveTo;
            }

            float progress = Mathf.Clamp01((now - moveStart) / moveSeconds);
            if (moveSnaps)
            {
                return progress < 1f ? moveFrom : moveTo;
            }

            Vector3 position = Vector3.Lerp(moveFrom, moveTo, progress);
            if (airborne)
            {
                position.y += Mathf.Sin(progress * Mathf.PI) * moveArcHeight;
            }

            return position;
        }

        private void UpdateContactShadow(float now)
        {
            if (contactShadow == null)
            {
                return;
            }

            float height = PositionAt(now).y - PositionAt(now, airborne: false).y;
            contactShadow.transform.localPosition = shadowRestPosition + Vector3.down * height;
            Color color = shadowRestColor;
            color.a /= 1f + height;
            if (isDying)
            {
                color.a *= 1f - FadeProgress(now);
            }

            contactShadow.color = color;
        }

        private void LateUpdate()
        {
            // The character clips keyframe the base equipment sprite along with the equipped pose.
            if (promotionPart != null && promotionPart.sprite != promotionSprite)
            {
                promotionPart.sprite = promotionSprite;
            }
        }

        private Vector3 LungeOffsetAt(float now)
        {
            return lungeDirection * (lunge.Arc(now) * lungeDistance);
        }

        private Vector3 KnockbackOffsetAt(float now)
        {
            return knockbackDirection * (knockback.Arc(now) * knockbackDistance);
        }

        /// <summary>
        /// Turns and sizes the body: it is mirrored when it faces away from the side it spawned facing, the cast pulse
        /// grows it about its centre, the wind-up squash and the death collapse change its shape with its bottom edge
        /// staying put.
        /// </summary>
        private void PoseBody(float now)
        {
            float pulseScale = 1f + (castPulseScale - 1f) * pulse.Arc(now);
            float squash = windUpSquash * windUp.Arc(now);
            float stretch = dashStretch * dash.Arc(now);
            float growth = GrowthAt(now);
            float shapeX = (1f + squash + stretch) * growth;
            float shapeY = (1f - squash - stretch * 0.5f) * growth;
            if (isDying && !PlaysDeathClip)
            {
                float progress = FadeProgress(now);
                shapeX *= Mathf.Lerp(1f, collapseWidth, progress);
                shapeY *= Mathf.Lerp(1f, collapseHeight, progress);
            }

            float turn = facing * spawnFacing;
            visualRoot.localScale = new Vector3(bodyRestScale.x * turn * pulseScale * shapeX, bodyRestScale.y * pulseScale * shapeY, bodyRestScale.z);
            float bottomAnchorShift = bodyRestScale.y * 0.5f * pulseScale * (1f - shapeY);
            visualRoot.localPosition = bodyRestPosition + Vector3.down * bottomAnchorShift;
        }

        /// <summary>1 at rest; a blinking unit shrinks to a sliver; while the unit grows it rises from a sliver to a little past full size and settles.</summary>
        private float GrowthAt(float now)
        {
            float shrink = blinkOut.Progress(now);
            if (shrink >= 0f && shrink < 1f)
            {
                return Mathf.Lerp(1f, 0.1f, shrink);
            }

            float progress = grow.Progress(now);
            if (progress < 0f)
            {
                return 1f;
            }

            const float peak = 0.7f;
            return progress < peak
                ? Mathf.Lerp(0.1f, growOvershoot, progress / peak)
                : Mathf.Lerp(growOvershoot, 1f, (progress - peak) / (1f - peak));
        }

        private void UpdateGlow(float now)
        {
            float alpha = glowAlpha * glowEffect.FadeOut(now);
            glow.enabled = alpha > 0f && !isDying;
            if (!glow.enabled)
            {
                return;
            }

            Color color = Color.Lerp(teamColor, Color.white, 0.5f);
            color.a = alpha;
            glow.color = color;
            float size = Mathf.Lerp(glowStartSize, glowEndSize, 1f - glowEffect.FadeOut(now));
            glow.transform.localScale = new Vector3(size, size, 1f);
        }

        private void SetFlash(float amount)
        {
            if (Mathf.Approximately(amount, shownFlash) && flashColor == shownFlashColor)
            {
                return;
            }

            ApplyFlash(body, amount);
            for (int i = 0; i < characterRenderers.Length; i++)
            {
                ApplyFlash(characterRenderers[i], amount);
            }
            shownFlash = amount;
            shownFlashColor = flashColor;
        }

        /// <summary>Sets the flash on one renderer, reading its property block first so its sprite texture stays.</summary>
        private void ApplyFlash(SpriteRenderer target, float amount)
        {
            flashBlock ??= new MaterialPropertyBlock();
            target.GetPropertyBlock(flashBlock);
            flashBlock.SetFloat(FLASH_AMOUNT_ID, amount);
            flashBlock.SetColor(FLASH_COLOR_ID, flashColor);
            target.SetPropertyBlock(flashBlock);
        }

        /// <summary>How far the death has got, 0 to 1: over the character's death clip, or the plain shape's collapse.</summary>
        private float FadeProgress(float now)
        {
            return Mathf.Clamp01((now - deathStart) / (PlaysDeathClip ? characterDeathSeconds : fadeSeconds));
        }

        /// <summary>A character with a death clip dies by that clip, which falls and fades on its own; others collapse and fade.</summary>
        private bool PlaysDeathClip => followsPlaybackClock && characterAnimator != null && deadClip.Exists;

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

        /// <summary>The sorting order of a living unit's body at height <paramref name="y"/>: units lower on the screen draw in front.</summary>
        public static int BodySortingOrderAt(float y)
        {
            return BODY_SORTING_ORDER - Mathf.RoundToInt(y * SORTING_STEPS_PER_CELL);
        }

        /// <summary>Units lower on the screen draw in front, and a dying unit draws behind the living.</summary>
        private void UpdateSorting()
        {
            int order = BodySortingOrderAt(transform.position.y);
            body.sortingOrder = isDying ? order - SORTING_STEPS_PER_CELL * 2 : order;
            for (int i = 0; i < characterRenderers.Length; i++)
            {
                characterRenderers[i].sortingOrder = body.sortingOrder + characterSortingOffsets[i];
            }
            for (int i = 0; i < characterSortingGroups.Length; i++)
            {
                characterSortingGroups[i].sortingLayerID = body.sortingLayerID;
                characterSortingGroups[i].sortingOrder = body.sortingOrder + characterSortingGroupOffsets[i];
            }
            rootRing.sortingOrder = body.sortingOrder - 1;
            glow.sortingOrder = body.sortingOrder - 2;
        }

        private void RefreshColor()
        {
            body.color = StatusTinted(teamColor);
        }

        /// <summary><paramref name="color"/> tinted by every status the unit has (poison, curse, hex, burn, rage, freeze, stun).</summary>
        private Color StatusTinted(Color color)
        {
            color = isPoisoned ? Color.Lerp(color, poisonColor, poisonTintAmount) : color;
            color = isCursed ? Color.Lerp(color, curseColor, curseTintAmount) : color;
            color = isHexed ? Color.Lerp(color, hexColor, hexTintAmount) : color;
            color = isBurning ? Color.Lerp(color, burnColor, burnTintAmount) : color;
            color = isRaging ? Color.Lerp(color, rageColor, rageTintAmount) : color;
            color = isFrozen ? Color.Lerp(color, freezeColor, freezeTintAmount) : color;
            return isStunned ? Color.Lerp(color, stunColor, stunTintAmount) : color;
        }

        /// <summary>The hero characters die with "Dead1", the monster characters with "Dead".</summary>
        private static int DeadStateOf(Animator animator)
        {
            return animator == null || animator.HasState(0, DEAD_STATE_ID) ? DEAD_STATE_ID : FALLBACK_DEAD_STATE_ID;
        }

        /// <summary>Starts an Animator state on real time (the prep board); in fights <see cref="PoseAnimation"/> poses the character instead.</summary>
        private void PlayAnimation(int stateId)
        {
            if (characterAnimator != null && !followsPlaybackClock && characterAnimator.gameObject.activeInHierarchy)
            {
                characterAnimator.Play(stateId, 0, 0f);
            }
        }

        /// <summary>
        /// The character's parts go back to their own colours, take the pose for playback time <paramref name="now"/>
        /// (which may animate a part's colour, like the arrow fading from the hand), then the status tint and the
        /// death fade. The hit flash is in <see cref="SetFlash"/>.
        /// </summary>
        private void PoseCharacter(float now)
        {
            for (int i = 0; i < characterRenderers.Length; i++)
            {
                characterRenderers[i].color = characterBaseColors[i];
            }

            PoseAnimation(now);
            Color tint = StatusTinted(Color.white);
            float fade = isDying && !PlaysDeathClip ? 1f - FadeProgress(now) : 1f;
            for (int i = 0; i < characterRenderers.Length; i++)
            {
                Color posed = characterRenderers[i].color;
                Color color = posed * tint;
                color.a = posed.a * fade;
                characterRenderers[i].color = color;
            }
        }

        /// <summary>
        /// Poses a character that follows the playback clock: dying, then an attack or cast window, then walking, then
        /// idle. Its Animator is disabled, so the pose holds until the next call.
        /// </summary>
        private void PoseAnimation(float now)
        {
            if (characterAnimator == null || !followsPlaybackClock || !characterAnimator.gameObject.activeInHierarchy)
            {
                return;
            }

            float actionTime = actionTrack.ClipTimeAt(now, attackClip, skillClip, followThroughSeconds, holdBetweenActionsSeconds, out ClipTiming actionClip);
            if (isDying && deadClip.Exists)
            {
                ShowPose(deadClip, deadClip.Clamp(FadeProgress(now) * deadClip.Length));
            }
            else if (actionTime >= 0f)
            {
                ShowPose(actionClip, actionTime);
            }
            else if (isMoving && walkClip.Exists)
            {
                ShowPose(walkClip, walkClip.Loop(now - moveStart));
            }
            else if (idleClip.Exists)
            {
                ShowPose(idleClip, idleClip.Loop(now));
            }
        }

        /// <summary>Sets the disabled Animator to <paramref name="clipTime"/> seconds into the clip and evaluates that pose (an Update right after a Play would not advance the time).</summary>
        private void ShowPose(ClipTiming clip, float clipTime)
        {
            characterAnimator.PlayInFixedTime(clip.StateId, 0, clipTime);
            characterAnimator.Update(0f);
        }

        private static Vector3 Abs(Vector3 value)
        {
            return new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));
        }
    }
}
