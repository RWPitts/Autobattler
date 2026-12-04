using System.Collections;
using System.Collections.Generic;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// The cluster along the bottom edge of a unit's own cell, drawn with sprites: a rank badge, an HP bar with a tick every
    /// 250 HP, and a mana bar. This object sits at the cell's centre; the layout stays within the cell. Colours live on the sprites in the prefab; this class only places and
    /// sizes them.
    /// </summary>
    public sealed class UnitBars : MonoBehaviour
    {
        private const int DEFAULT_SORTING_ORDER = 50;
        private const int HOVERED_SORTING_ORDER = 200;

        [Header("Sprites")]
        [SerializeField, Tooltip("Dark backing behind the HP bar.")]
        private SpriteRenderer hpBack;

        [SerializeField, Tooltip("The HP bar's fill. It shrinks from the right as HP drops.")]
        private SpriteRenderer hpFill;

        [SerializeField, Tooltip("A thin mark copied along the HP bar every 'HP Per Tick' HP. The prefab keeps it switched off.")]
        private SpriteRenderer hpTickTemplate;

        [SerializeField, Tooltip("Dark backing behind the mana bar.")]
        private SpriteRenderer manaBack;

        [SerializeField, Tooltip("The mana bar's fill.")]
        private SpriteRenderer manaFill;

        [SerializeField, Tooltip("The round backing of the rank badge. The digit is its child, so popping the badge pops both.")]
        private SpriteRenderer rankBack;

        [SerializeField, Tooltip("The rank number drawn on the badge: its sprite is swapped for the unit's rank.")]
        private SpriteRenderer rankDigit;

        [SerializeField, Tooltip("The digit sprites for ranks 1 to 9, rank 1 first.")]
        private Sprite[] rankDigits;

        [Header("Layout")]
        [SerializeField, Min(0.1f), Tooltip("Width of both bars in world units (a cell is 1).")]
        private float barWidth = 0.86f;

        [SerializeField, Min(0.01f), Tooltip("Height of the HP bar in world units.")]
        private float hpBarHeight = 0.1f;

        [SerializeField, Min(0.01f), Tooltip("Height of the mana bar in world units.")]
        private float manaBarHeight = 0.06f;

        [SerializeField, Min(0f), Tooltip("Space between the rank badge, the HP bar and the mana bar.")]
        private float gap = 0.02f;

        [SerializeField, Min(0f), Tooltip("Space between the cell's bottom edge and the first row (the rank badge).")]
        private float edgeInset = 0.02f;

        [SerializeField, Min(0.01f), Tooltip("Width of one HP tick mark in world units.")]
        private float tickWidth = 0.02f;

        [SerializeField, Min(0.01f), Tooltip("Diameter of the rank badge in world units.")]
        private float rankSize = 0.21f;

        [SerializeField, Range(0.1f, 1f), Tooltip("How much of the badge's diameter the digit fills.")]
        private float digitFill = 0.75f;

        [Header("Shield")]
        [SerializeField, Tooltip("Colour of the shield segment drawn on the HP bar: it follows the HP fill, and covers the end of the bar when HP is full.")]
        private Color shieldColor = new Color(0.45f, 0.85f, 1f, 1f);

        [Header("Tuning")]
        [SerializeField, Min(1), Tooltip("An HP tick mark is drawn every this many HP, so a bigger unit shows more segments.")]
        private int hpPerTick = 250;

        [Header("Gear pips (prep only)")]
        [SerializeField, Min(0.01f), Tooltip("Diameter of a gear slot pip in world units, big enough to read at the normal zoom; the pips sit in a row to the right of the rank badge.")]
        private float pipSize = 0.14f;

        [SerializeField, Tooltip("Colour of a free gear slot.")]
        private Color emptyPipColor = new Color(0.16f, 0.15f, 0.27f, 0.9f);

        [SerializeField, Tooltip("Colour of a slot holding a normal piece.")]
        private Color normalPipColor = new Color(0.96f, 0.92f, 0.82f, 1f);

        [SerializeField, Tooltip("Colour of a slot holding a Masterwork piece.")]
        private Color masterworkPipColor = new Color(1f, 0.78f, 0.22f, 1f);

        [SerializeField, Tooltip("Colour of a slot holding an ability piece.")]
        private Color abilityPipColor = new Color(0.72f, 0.45f, 0.98f, 1f);

        [SerializeField, Tooltip("Colour of a slot holding a combined piece.")]
        private Color combinedPipColor = new Color(0.27f, 0.82f, 0.76f, 1f);

        private readonly List<SpriteRenderer> ticks = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> pips = new List<SpriteRenderer>();
        private SpriteRenderer[] barRenderers = System.Array.Empty<SpriteRenderer>();
        private int[] sortingOffsets = System.Array.Empty<int>();
        private SpriteRenderer shieldFill;
        private bool hasMana;

        /// <summary>Lays the bars out for a unit. A <paramref name="maxMana"/> of 0 hides the mana bar.</summary>
        public void Initialize(int rank, int maxHp, int maxMana)
        {
            hasMana = maxMana > 0;
            float bottom = -BoardLayout.UNIT_SIZE / 2f + edgeInset;
            float rankY = bottom + rankSize / 2f;
            float hpY = bottom + rankSize + gap + hpBarHeight / 2f;
            float manaY = bottom + rankSize + gap + hpBarHeight + gap + manaBarHeight / 2f;

            PlaceBack(hpBack, hpY, hpBarHeight);
            manaBack.gameObject.SetActive(hasMana);
            manaFill.gameObject.SetActive(hasMana);
            PlaceBack(manaBack, manaY, manaBarHeight);
            LayoutRank(rank, rankY);
            LayoutTicks(maxHp, hpY);
            EnsureShieldFill();
            CacheRenderers();
            SetHovered(false);
        }

        /// <summary>Draws the bars behind all units unless this unit is hovered.</summary>
        public void SetHovered(bool isHovered)
        {
            int baseOrder = isHovered ? HOVERED_SORTING_ORDER : DEFAULT_SORTING_ORDER;
            for (int i = 0; i < barRenderers.Length; i++)
            {
                if (barRenderers[i] != null)
                {
                    barRenderers[i].sortingOrder = baseOrder + sortingOffsets[i];
                }
            }
        }

        private void CacheRenderers()
        {
            barRenderers = GetComponentsInChildren<SpriteRenderer>(true);
            sortingOffsets = new int[barRenderers.Length];
            int baseOrder = int.MaxValue;
            for (int i = 0; i < barRenderers.Length; i++)
            {
                baseOrder = Mathf.Min(baseOrder, barRenderers[i].sortingOrder);
            }

            for (int i = 0; i < barRenderers.Length; i++)
            {
                sortingOffsets[i] = barRenderers[i].sortingOrder - baseOrder;
            }
        }

        public void Refresh(UnitDisplayState state)
        {
            SetFill(hpFill, hpBack.transform.localPosition.y, hpBarHeight, state.HpFraction());
            SetShieldSegment(state.HpFraction(), state.ShieldFraction());
            if (hasMana)
            {
                SetFill(manaFill, manaBack.transform.localPosition.y, manaBarHeight, state.ManaFraction());
            }
        }

        /// <summary>Pops the rank badge: it grows from nothing past its size and settles. Runs on real time.</summary>
        public void PopRank(float seconds, float overshoot)
        {
            StartCoroutine(PopRoutine(rankBack.transform, rankSize, seconds, overshoot));
        }

        /// <summary>Pops the gear pip at <paramref name="index"/> the same way. Runs on real time.</summary>
        public void PopGearPip(int index, float seconds, float overshoot)
        {
            if (index >= 0 && index < pips.Count && isActiveAndEnabled)
            {
                StartCoroutine(PopRoutine(pips[index].transform, pipSize, seconds, overshoot));
            }
        }

        private static IEnumerator PopRoutine(Transform target, float size, float seconds, float overshoot)
        {
            float start = Time.unscaledTime;
            float progress = 0f;
            while (progress < 1f && target != null)
            {
                progress = Mathf.Clamp01((Time.unscaledTime - start) / Mathf.Max(seconds, 0.0001f));
                target.localScale = new Vector3(size, size, 1f) * Easing.Pop(progress, overshoot);
                yield return null;
            }
        }

        private void LayoutRank(int rank, float rankY)
        {
            rankBack.transform.localPosition = new Vector3(0f, rankY, 0f);
            rankBack.transform.localScale = new Vector3(rankSize, rankSize, 1f);
            rankDigit.transform.localPosition = Vector3.zero;

            // The digit is a child of the badge, so its scale is relative to the badge's.
            rankDigit.transform.localScale = new Vector3(digitFill, digitFill, 1f);
            ShowRank(rank);
        }

        /// <summary>Shows one pip per gear slot to the right of the rank badge: filled in its kind's colour for each worn piece, dark for each free slot.</summary>
        public void ShowGearPips(int slots, IReadOnlyList<GearKind> worn)
        {
            bool isAdded = false;
            while (pips.Count < slots)
            {
                var pip = new GameObject("GearPip").AddComponent<SpriteRenderer>();
                pip.transform.SetParent(transform, false);
                pip.sprite = rankBack.sprite;
                pip.sortingLayerID = rankBack.sortingLayerID;
                pip.sortingOrder = rankBack.sortingOrder;
                pips.Add(pip);
                isAdded = true;
            }

            float y = rankBack.transform.localPosition.y;
            float startX = rankSize / 2f + gap + pipSize / 2f;
            for (int i = 0; i < pips.Count; i++)
            {
                pips[i].gameObject.SetActive(i < slots);
                pips[i].transform.localPosition = new Vector3(startX + i * (pipSize + gap), y, 0f);
                pips[i].transform.localScale = new Vector3(pipSize, pipSize, 1f);
                pips[i].color = i < worn.Count ? PipColor(worn[i]) : emptyPipColor;
            }

            if (isAdded)
            {
                CacheRenderers();
                SetHovered(false);
            }
        }

        private Color PipColor(GearKind kind)
        {
            switch (kind)
            {
                case GearKind.Masterwork:
                    return masterworkPipColor;
                case GearKind.Ability:
                    return abilityPipColor;
                case GearKind.Combined:
                    return combinedPipColor;
                default:
                    return normalPipColor;
            }
        }

        /// <summary>Draws a rank's digit on the badge.</summary>
        public void ShowRank(int rank)
        {
            rankDigit.sprite = rankDigits[Mathf.Clamp(rank, 1, rankDigits.Length) - 1];
        }

        private void LayoutTicks(int maxHp, float hpY)
        {
            int tickCount = (maxHp - 1) / hpPerTick;
            while (ticks.Count < tickCount)
            {
                SpriteRenderer tick = Instantiate(hpTickTemplate, transform);
                tick.name = "HpTick";
                ticks.Add(tick);
            }

            for (int i = 0; i < ticks.Count; i++)
            {
                bool shown = i < tickCount;
                ticks[i].gameObject.SetActive(shown);
                if (shown)
                {
                    float fraction = (i + 1) * hpPerTick / (float)maxHp;
                    ticks[i].transform.localPosition = new Vector3((fraction - 0.5f) * barWidth, hpY, 0f);
                    ticks[i].transform.localScale = new Vector3(tickWidth, hpBarHeight, 1f);
                }
            }
        }

        /// <summary>The shield is a copy of the HP fill in the shield colour, drawn just above it.</summary>
        private void EnsureShieldFill()
        {
            if (shieldFill != null)
            {
                return;
            }

            shieldFill = Instantiate(hpFill, transform);
            shieldFill.name = "ShieldFill";
            shieldFill.color = shieldColor;
            shieldFill.sortingOrder = hpFill.sortingOrder + 1;
        }

        /// <summary>Draws the shield after the HP fill; when it would run past the end of the bar it is pushed back so its right edge meets the bar's.</summary>
        private void SetShieldSegment(float hpFraction, float shieldFraction)
        {
            shieldFill.gameObject.SetActive(shieldFraction > 0f);
            if (shieldFraction <= 0f)
            {
                return;
            }

            float width = barWidth * shieldFraction;
            float left = Mathf.Min(barWidth * hpFraction, barWidth - width);
            float y = hpBack.transform.localPosition.y;
            shieldFill.transform.localPosition = new Vector3(left + width / 2f - barWidth / 2f, y, 0f);
            shieldFill.transform.localScale = new Vector3(width, hpBarHeight, 1f);
        }

        private void PlaceBack(SpriteRenderer back, float y, float height)
        {
            back.transform.localPosition = new Vector3(0f, y, 0f);
            back.transform.localScale = new Vector3(barWidth, height, 1f);
        }

        private void SetFill(SpriteRenderer fill, float y, float height, float fraction)
        {
            float width = barWidth * fraction;
            fill.transform.localPosition = new Vector3((width - barWidth) / 2f, y, 0f);
            fill.transform.localScale = new Vector3(width, height, 1f);
        }
    }
}
