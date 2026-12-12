using System.Collections;
using System.Collections.Generic;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// The cluster along the bottom edge of a unit's own cell, drawn with sprites: a level badge (one or two digits), an HP bar with a tick every
    /// 250 HP, and a mana bar. This object sits at the cell's centre; the layout stays within the cell. Colours live on the sprites in the prefab; this class only places and
    /// sizes them.
    /// </summary>
    public sealed class UnitBars : MonoBehaviour
    {
        /// <summary>The lowest sorting order of a bar that isn't hovered: above the board, behind every unit.</summary>
        public const int DEFAULT_SORTING_ORDER = 50;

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

        [SerializeField, Tooltip("A dark copy of the badge's backing drawn just under it, a little bigger, so the badge stands out on fire and other bright effects. A child of the badge, so it pops with it.")]
        private SpriteRenderer rankOutline;

        [SerializeField, Tooltip("The level's last digit drawn on the badge: its sprite is swapped for the unit's level. A copy draws the first digit of a two-digit level.")]
        private SpriteRenderer rankDigit;

        [SerializeField, Tooltip("The digit sprites 0 to 9, 0 first.")]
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

        [SerializeField, Min(0f), Tooltip("How far the dark outline reaches past the rank badge on every side, in world units.")]
        private float rankOutlineWidth = 0.02f;

        [SerializeField, Range(0.1f, 1f), Tooltip("How much of the badge's diameter the digit fills.")]
        private float digitFill = 0.75f;

        [SerializeField, Min(1f), Tooltip("How much wider than tall the badge grows for a two-digit level, so both digits keep the one-digit size.")]
        private float twoDigitWidth = 1.45f;

        [SerializeField, Range(0.1f, 1f), Tooltip("The share of a digit sprite's width its drawn shape covers; the two digits of a two-digit level sit this far apart.")]
        private float digitShapeWidth = 0.6f;

        [SerializeField, Range(0f, 1f), Tooltip("Space between the two digits of a two-digit level, as a share of one digit's width.")]
        private float digitSpacing = 0.12f;

        [Header("Shield")]
        [SerializeField, Tooltip("Colour of the shield segment drawn on the HP bar: it follows the HP fill, and covers the end of the bar when HP is full.")]
        private Color shieldColor = new Color(0.45f, 0.85f, 1f, 1f);

        [Header("Mana slow")]
        [SerializeField, Tooltip("Colour of the mana bar's fill while the unit's mana is slowed (a Cutpurse's Pickpocket): a grey-violet in place of the bar's own colour.")]
        private Color slowedManaColor = new Color(0.6f, 0.52f, 0.72f, 1f);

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
        private SpriteRenderer tensDigit;
        private float rankWidth;
        private bool hasMana;
        private Color manaRestColor;
        private bool hasManaRestColor;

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
                if (!hasManaRestColor)
                {
                    manaRestColor = manaFill.color;
                    hasManaRestColor = true;
                }

                manaFill.color = state.IsManaSlowed ? slowedManaColor : manaRestColor;
            }
        }

        /// <summary>Pops the rank badge: it grows from nothing past its size and settles. Runs on real time.</summary>
        public void PopRank(float seconds, float overshoot)
        {
            StartCoroutine(PopRoutine(rankBack.transform, new Vector2(rankWidth, rankSize), seconds, overshoot));
        }

        /// <summary>Pops the gear pip at <paramref name="index"/> the same way. Runs on real time.</summary>
        public void PopGearPip(int index, float seconds, float overshoot)
        {
            if (index >= 0 && index < pips.Count && isActiveAndEnabled)
            {
                StartCoroutine(PopRoutine(pips[index].transform, new Vector2(pipSize, pipSize), seconds, overshoot));
            }
        }

        private static IEnumerator PopRoutine(Transform target, Vector2 size, float seconds, float overshoot)
        {
            float start = Time.unscaledTime;
            float progress = 0f;
            while (progress < 1f && target != null)
            {
                progress = Mathf.Clamp01((Time.unscaledTime - start) / Mathf.Max(seconds, 0.0001f));
                float pop = Easing.Pop(progress, overshoot);
                target.localScale = new Vector3(size.x * pop, size.y * pop, 1f);
                yield return null;
            }
        }

        private void LayoutRank(int rank, float rankY)
        {
            rankBack.transform.localPosition = new Vector3(0f, rankY, 0f);
            if (tensDigit == null)
            {
                tensDigit = Instantiate(rankDigit, rankBack.transform);
                tensDigit.name = "TensDigit";
            }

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

            for (int i = 0; i < pips.Count; i++)
            {
                pips[i].gameObject.SetActive(i < slots);
                pips[i].transform.localScale = new Vector3(pipSize, pipSize, 1f);
                pips[i].color = i < worn.Count ? PipColor(worn[i]) : emptyPipColor;
            }

            PlacePips();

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

        /// <summary>The pips sit in a row just right of the badge, however wide it is.</summary>
        private void PlacePips()
        {
            float y = rankBack.transform.localPosition.y;
            float startX = rankWidth / 2f + rankOutlineWidth + gap + pipSize / 2f;
            for (int i = 0; i < pips.Count; i++)
            {
                pips[i].transform.localPosition = new Vector3(startX + i * (pipSize + gap), y, 0f);
            }
        }

        /// <summary>Draws a level on the badge: one digit in the round badge, or two digits side by side in a wider one.</summary>
        public void ShowRank(int rank)
        {
            int level = Mathf.Clamp(rank, 1, SimulationRules.MAX_RANK);
            bool isTwoDigits = level >= 10;
            float widthFactor = isTwoDigits ? twoDigitWidth : 1f;
            rankWidth = rankSize * widthFactor;
            rankBack.transform.localScale = new Vector3(rankWidth, rankSize, 1f);

            // The outline and the digits are children of the badge, so their scale and place are relative to the badge's.
            float outlineGrowth = 2f * rankOutlineWidth;
            rankOutline.transform.localScale = new Vector3(1f + outlineGrowth / rankWidth, 1f + outlineGrowth / rankSize, 1f);
            var digitScale = new Vector3(digitFill / widthFactor, digitFill, 1f);
            float digitWidth = rankDigits[0].bounds.size.x * digitShapeWidth;
            float offset = isTwoDigits ? digitWidth * digitFill * (1f + digitSpacing) / 2f / widthFactor : 0f;
            rankDigit.sprite = rankDigits[level % 10];
            rankDigit.transform.localScale = digitScale;
            rankDigit.transform.localPosition = new Vector3(offset, 0f, 0f);
            tensDigit.gameObject.SetActive(isTwoDigits);
            if (isTwoDigits)
            {
                tensDigit.sprite = rankDigits[level / 10];
                tensDigit.transform.localScale = digitScale;
                tensDigit.transform.localPosition = new Vector3(-offset, 0f, 0f);
            }

            PlacePips();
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
