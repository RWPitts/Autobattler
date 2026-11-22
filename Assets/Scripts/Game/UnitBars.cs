using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// The cluster along the top edge of a unit's own cell, drawn with sprites: stars, an HP bar with a tick every
    /// 250 HP, and a mana bar. This object sits at the cell's centre; the layout hangs from the cell's top edge, so
    /// the bars never reach into the cell above. Colours live on the sprites in the prefab; this class only places and
    /// sizes them.
    /// </summary>
    public sealed class UnitBars : MonoBehaviour
    {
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

        [SerializeField, Tooltip("The star badge: one pip per star level (up to 3), first pip first.")]
        private SpriteRenderer[] starPips;

        [Header("Layout")]
        [SerializeField, Min(0.1f), Tooltip("Width of both bars in world units (a cell is 1).")]
        private float barWidth = 0.86f;

        [SerializeField, Min(0.01f), Tooltip("Height of the HP bar in world units.")]
        private float hpBarHeight = 0.1f;

        [SerializeField, Min(0.01f), Tooltip("Height of the mana bar in world units.")]
        private float manaBarHeight = 0.06f;

        [SerializeField, Min(0f), Tooltip("Space between the pips, the HP bar and the mana bar.")]
        private float gap = 0.02f;

        [SerializeField, Min(0f), Tooltip("Space between the cell's top edge and the first row (the star pips).")]
        private float topInset = 0.02f;

        [SerializeField, Min(0.01f), Tooltip("Width of one HP tick mark in world units.")]
        private float tickWidth = 0.02f;

        [SerializeField, Min(0.01f), Tooltip("Size of one star pip in world units.")]
        private float pipSize = 0.09f;

        [SerializeField, Min(0.01f), Tooltip("Distance between pip centres in world units.")]
        private float pipSpacing = 0.12f;

        [Header("Tuning")]
        [SerializeField, Min(1), Tooltip("An HP tick mark is drawn every this many HP, so a bigger unit shows more segments.")]
        private int hpPerTick = 250;

        private readonly List<SpriteRenderer> ticks = new List<SpriteRenderer>();
        private bool hasMana;

        /// <summary>Lays the bars out for a unit. A <paramref name="maxMana"/> of 0 hides the mana bar.</summary>
        public void Initialize(int starLevel, int maxHp, int maxMana)
        {
            hasMana = maxMana > 0;
            float top = BoardLayout.CELL_SIZE / 2f - topInset;
            float pipY = top - pipSize / 2f;
            float hpY = top - pipSize - gap - hpBarHeight / 2f;
            float manaY = top - pipSize - gap - hpBarHeight - gap - manaBarHeight / 2f;

            PlaceBack(hpBack, hpY, hpBarHeight);
            manaBack.gameObject.SetActive(hasMana);
            manaFill.gameObject.SetActive(hasMana);
            PlaceBack(manaBack, manaY, manaBarHeight);
            LayoutStars(starLevel, pipY);
            LayoutTicks(maxHp, hpY);
        }

        public void Refresh(UnitDisplayState state)
        {
            SetFill(hpFill, hpBack.transform.localPosition.y, hpBarHeight, state.HpFraction());
            if (hasMana)
            {
                SetFill(manaFill, manaBack.transform.localPosition.y, manaBarHeight, state.ManaFraction());
            }
        }

        /// <summary>Pops the shown star pips in one after another: each grows from nothing past its size and settles, the first at once. Runs on real time.</summary>
        public void PopStars(float staggerSeconds, float seconds, float overshoot)
        {
            StartCoroutine(PopStarsRoutine(staggerSeconds, seconds, overshoot));
        }

        private IEnumerator PopStarsRoutine(float staggerSeconds, float seconds, float overshoot)
        {
            float start = Time.unscaledTime;
            float last = 0f;
            while (last < 1f)
            {
                last = 1f;
                for (int i = 0; i < starPips.Length; i++)
                {
                    if (!starPips[i].gameObject.activeSelf)
                    {
                        continue;
                    }

                    float progress = Mathf.Clamp01((Time.unscaledTime - start - i * staggerSeconds) / Mathf.Max(seconds, 0.0001f));
                    starPips[i].transform.localScale = new Vector3(pipSize, pipSize, 1f) * Easing.Pop(progress, overshoot);
                    last = Mathf.Min(last, progress);
                }

                yield return null;
            }
        }

        private void LayoutStars(int starLevel, float pipY)
        {
            for (int i = 0; i < starPips.Length; i++)
            {
                bool shown = i < starLevel;
                starPips[i].gameObject.SetActive(shown);
                float x = (i - (starLevel - 1) / 2f) * pipSpacing;
                starPips[i].transform.localPosition = new Vector3(x, pipY, 0f);
                starPips[i].transform.localScale = new Vector3(pipSize, pipSize, 1f);
            }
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
