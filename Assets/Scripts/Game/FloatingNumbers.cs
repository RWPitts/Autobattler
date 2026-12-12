using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// Damage and healing numbers that pop up over a unit, rise and fade. They are UI Toolkit labels in the
    /// battle document's float layer, placed from world positions each frame, and they run in real time. Quick hits
    /// on a unit merge into one running number that ticks up (see <see cref="NumberMerger"/>); crits always get their
    /// own yellow number. A unit's numbers stack: a new one starts one line above the newest one still showing
    /// (see <see cref="NumberStack"/>).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class FloatingNumbers : MonoBehaviour
    {
        private const string LAYER_NAME = "float-layer";
        private const string LABEL_CLASS = "floating-number";
        private const int MAX_ACTIVE = 80;

        [Header("Motion")]
        [SerializeField, Min(0.05f), Tooltip("Real seconds a number takes to rise and fade out. A number that gets a new hit fades again from that hit.")]
        private float lifetimeSeconds = 0.6f;

        [SerializeField, Min(0f), Tooltip("How far a number rises, in world units (a cell is 1).")]
        private float riseDistance = 0.3f;

        [SerializeField, Min(1), Tooltip("How many numbers of one unit can stack, one line above the other, before the stack wraps back to the base position.")]
        private int maxStackedLines = 3;

        [SerializeField, Min(0.01f), Tooltip("Height of one line of a normal-size number, in world units. A bigger number gets proportionally more room.")]
        private float lineHeight = 0.3f;

        [SerializeField, Min(0f), Tooltip("Each number starts this far left or right of the unit's centre at random, in world units, so numbers in a row do not hide each other.")]
        private float sideSpread = 0.2f;

        [SerializeField, Tooltip("How far above the unit's centre a number starts, in world units. 0 starts it over the body, below the bars along the cell's top edge.")]
        private float startHeight = 0f;

        [SerializeField, Min(1f), Tooltip("A new number starts this many times its size and shrinks to normal (1 is no pop).")]
        private float popScale = 1.4f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds a pop takes to shrink back to normal size, for a new number and for a hit that joins a running number.")]
        private float popSeconds = 0.12f;

        [Header("Merging")]
        [SerializeField, Min(0f), Tooltip("A hit joins its unit's running number when the last hit on that number was less than this many real seconds ago. Otherwise it starts a new number. Crits never join.")]
        private float mergeWindowSeconds = 0.3f;

        [SerializeField, Min(0.05f), Tooltip("A running number stops taking hits this many real seconds after it first appeared, so a unit under constant fire still gets fresh numbers.")]
        private float maxRunningSeconds = 1f;

        [SerializeField, Min(1f), Tooltip("How much bigger a running number pops each time a hit joins it (1.25 is 25 percent), shrinking back over 'Pop Seconds'.")]
        private float mergePopScale = 1.25f;

        [Header("Look")]
        [SerializeField, Min(1), Tooltip("Font size of a normal damage number and a heal number, in UI pixels on the 1920 x 1080 reference screen.")]
        private int normalFontSize = 34;

        [SerializeField, Min(1), Tooltip("Font size of a crit's number: bigger than a normal one (about 1.4 times).")]
        private int critFontSize = 48;

        [SerializeField, Tooltip("Colour of a normal damage number.")]
        private Color normalColor = new Color(1f, 1f, 1f, 1f);

        [SerializeField, Tooltip("Colour of a crit's number.")]
        private Color critColor = new Color(1f, 0.85f, 0.1f, 1f);

        [SerializeField, Tooltip("Colour of the number of a backstab, a hit that dealt double damage.")]
        private Color backstabColor = new Color(1f, 0.3f, 0.55f, 1f);

        [SerializeField, Tooltip("Colour of a heal number.")]
        private Color healColor = new Color(0.35f, 1f, 0.45f, 1f);

        [SerializeField, Tooltip("Colour of a shield number (the shield given, and the damage a shield took).")]
        private Color shieldColor = new Color(0.45f, 0.85f, 1f, 1f);

        [SerializeField, Tooltip("Colour of the number of Thorns damage.")]
        private Color thornsColor = new Color(0.55f, 0.85f, 0.2f, 1f);

        [SerializeField, Min(1), Tooltip("Font size of a poison pulse's number: smaller than a normal one, since a poison pulses again and again.")]
        private int poisonFontSize = 24;

        [SerializeField, Tooltip("Colour of a poison pulse's number.")]
        private Color poisonColor = new Color(0.45f, 0.95f, 0.25f, 1f);

        [SerializeField, Tooltip("Colour of a burn pulse's number: a warm orange, paler than the Deadeye execute's.")]
        private Color burnColor = new Color(1f, 0.62f, 0.25f, 1f);

        [SerializeField, Tooltip("Colour of the number of a Deadeye's double damage on a wounded target.")]
        private Color executeColor = new Color(1f, 0.5f, 0.1f, 1f);

        [SerializeField, Tooltip("Colour of the number of a sudden-death pulse.")]
        private Color suddenDeathColor = new Color(0.85f, 0.25f, 1f, 1f);

        [SerializeField, Tooltip("Colour of the gold number a player's Cutpurse earns with a killing blow.")]
        private Color goldColor = new Color(1f, 0.82f, 0.2f, 1f);

        [Header("Callouts")]
        [SerializeField, Min(1), Tooltip("Font size of a capstone's name called out over its unit, in UI pixels on the 1920 x 1080 reference screen.")]
        private int calloutFontSize = 40;

        [SerializeField, Tooltip("Colour of a capstone's name called out over its unit.")]
        private Color calloutColor = new Color(1f, 0.8f, 0.2f, 1f);

        [SerializeField, Min(0.05f), Tooltip("Real seconds a callout takes to rise and fade out: longer than a number's, so the name can be read.")]
        private float calloutSeconds = 1.4f;

        [Header("Level-ups")]
        [SerializeField, Min(1), Tooltip("Font size of the stats a unit gained with a level, one stat a line, in UI pixels on the 1920 x 1080 reference screen. Small, since a whole board may level at once.")]
        private int gainFontSize = 24;

        [SerializeField, Tooltip("Colour of the stats a unit gained with a level.")]
        private Color gainColor = new Color(0.55f, 1f, 0.6f, 1f);

        [SerializeField, Min(1), Tooltip("Font size of the line naming what a level-up's milestone brings.")]
        private int unlockFontSize = 30;

        [SerializeField, Tooltip("Colour of the line naming what a level-up's milestone brings.")]
        private Color unlockColor = new Color(1f, 0.93f, 0.55f, 1f);

        [SerializeField, Min(0.05f), Tooltip("Real seconds a level-up's lines take to rise and fade out.")]
        private float levelUpSeconds = 1.8f;

        [SerializeField, Min(0f), Tooltip("How far above the unit's centre the stats line of a level-up starts, in world units (a cell is 1), so it clears the head. The milestone's line sits above it, and neither joins the stack of damage numbers.")]
        private float levelUpHeight = 0.6f;

        private readonly List<ActiveNumber> active = new List<ActiveNumber>();
        private readonly Stack<Label> spare = new Stack<Label>();
        private NumberStack stack;
        private NumberMerger merger;
        private VisualElement layer;
        private Camera worldCamera;

        private void Start()
        {
            layer = GetComponent<UIDocument>().rootVisualElement.Q(LAYER_NAME);
            worldCamera = Camera.main;
            stack = new NumberStack(maxStackedLines, lifetimeSeconds, riseDistance);
            merger = new NumberMerger(mergeWindowSeconds, maxRunningSeconds);
        }

        public void ShowDamage(UnitView unit, int amount, bool isCrit, bool isBackstab = false)
        {
            Show(unit, isBackstab ? NumberKind.Backstab : NumberKind.Damage, amount, isCrit);
        }

        public void ShowHeal(UnitView unit, int amount)
        {
            Show(unit, NumberKind.Heal, amount, false);
        }

        /// <summary>A shield given to a unit.</summary>
        public void ShowShield(UnitView unit, int amount)
        {
            Show(unit, NumberKind.Shield, amount, false);
        }

        /// <summary>The part of a hit that the unit's shield took, in brackets.</summary>
        public void ShowAbsorbed(UnitView unit, int amount)
        {
            Show(unit, NumberKind.Absorbed, amount, false);
        }

        /// <summary>The damage a Thorns unit returned.</summary>
        public void ShowThorns(UnitView unit, int amount)
        {
            Show(unit, NumberKind.Thorns, amount, false);
        }

        /// <summary>One pulse of a poison or a burn (<see cref="NumberKind.Poison"/> or <see cref="NumberKind.Burn"/>).</summary>
        public void ShowPulse(UnitView unit, NumberKind kind, int amount)
        {
            Show(unit, kind, amount, false);
        }

        /// <summary>A Deadeye's double damage: as big as a crit's number and never merged, in its own colour.</summary>
        public void ShowExecute(UnitView unit, int amount)
        {
            Show(unit, NumberKind.Execute, amount, true);
        }

        /// <summary>The gold a player's Cutpurse earned with a killing blow: a "+1" in gold over the Cutpurse.</summary>
        public void ShowGold(UnitView unit, int amount)
        {
            Show(unit, NumberKind.Gold, amount, false);
        }

        /// <summary>The HP a pulse of sudden death took.</summary>
        public void ShowSuddenDeath(UnitView unit, int amount)
        {
            Show(unit, NumberKind.SuddenDeath, amount, false);
        }

        /// <summary>A capstone's name over its unit: in gold, a little bigger than a number and held longer. It never merges.</summary>
        public void ShowCallout(UnitView unit, string text)
        {
            if (layer == null || string.IsNullOrEmpty(text))
            {
                return;
            }

            float now = Time.unscaledTime;
            ActiveNumber callout = Spawn(unit, text, calloutColor, calloutFontSize, now, calloutSeconds);
            stack.Extend(callout.Slot, now + calloutSeconds - lifetimeSeconds);
        }

        /// <summary>
        /// A level-up over its unit: the stats gained, and above them what its milestone brings (null for none), on two
        /// lines so that two neighbours' do not run together. A unit in the top row has both lowered to stay on screen.
        /// </summary>
        public void ShowLevelUp(UnitView unit, string gain, string unlock)
        {
            if (layer == null)
            {
                return;
            }

            float gainHeight = HeightOf(gain, gainFontSize);
            string name = unlock == null ? null : OnTwoLines(unlock);
            float nameHeight = HeightOf(name, unlockFontSize);
            float above = (gainHeight + nameHeight) / 2f;

            Vector3 origin = unit.Position + new Vector3(0f, levelUpHeight, 0f);
            float top = origin.y + above + nameHeight / 2f + riseDistance;
            float screenTop = worldCamera.ViewportToWorldPoint(new Vector3(0.5f, 1f, worldCamera.nearClipPlane)).y;
            origin.y -= Mathf.Max(0f, top - screenTop);

            float now = Time.unscaledTime;
            if (gainHeight > 0f)
            {
                StartLabel(origin, null, gain, gainColor, gainFontSize, now, levelUpSeconds);
            }

            if (nameHeight > 0f)
            {
                StartLabel(origin + new Vector3(0f, above, 0f), null, name, unlockColor, unlockFontSize, now, levelUpSeconds);
            }
        }

        private float HeightOf(string text, int fontSize)
        {
            return string.IsNullOrEmpty(text) ? 0f : text.Split('\n').Length * LineHeightOf(fontSize);
        }

        /// <summary><paramref name="text"/> broken at its space nearest the middle.</summary>
        private static string OnTwoLines(string text)
        {
            int middle = text.Length / 2;
            int best = -1;
            for (int i = text.IndexOf(' '); i >= 0; i = text.IndexOf(' ', i + 1))
            {
                if (best < 0 || Mathf.Abs(i - middle) < Mathf.Abs(best - middle))
                {
                    best = i;
                }
            }

            return best < 0 ? text : text.Substring(0, best) + "\n" + text.Substring(best + 1);
        }

        public void Clear()
        {
            foreach (ActiveNumber number in active)
            {
                Retire(number);
            }

            active.Clear();
            stack.Clear();
            merger.Clear();
        }

        private void Show(UnitView unit, NumberKind kind, int amount, bool isCrit)
        {
            if (layer == null)
            {
                return;
            }

            float now = Time.unscaledTime;
            MergeResult merge = merger.Add(unit, kind, amount, isCrit, now);
            if (!merge.IsNew && merge.Number.Display is ActiveNumber shown && shown.IsShowing)
            {
                shown.Label.text = FormatText(kind, merge.Number.Total);
                shown.FadeStartTime = now;
                shown.PopStartTime = now;
                shown.PopScale = mergePopScale;
                stack.Extend(shown.Slot, now);
                return;
            }

            int fontSize = isCrit ? critFontSize : kind == NumberKind.Poison || kind == NumberKind.Burn ? poisonFontSize : normalFontSize;
            merge.Number.Display = Spawn(unit, FormatText(kind, merge.Number.Total), ColorFor(kind, isCrit), fontSize, now, lifetimeSeconds);
        }

        /// <summary>Starts a new label over a unit, on the next free line of its stack, that rises and fades over <paramref name="lifetime"/>.</summary>
        private ActiveNumber Spawn(UnitView unit, string text, Color color, int fontSize, float now, float lifetime)
        {
            StackSlot slot = stack.Claim(unit, now, LineHeightOf(fontSize));
            float sideOffset = Random.Range(-sideSpread, sideSpread);
            Vector3 origin = unit.Position + new Vector3(sideOffset, startHeight + slot.Offset, 0f);
            return StartLabel(origin, slot, text, color, fontSize, now, lifetime);
        }

        private float LineHeightOf(int fontSize)
        {
            return lineHeight * fontSize / normalFontSize;
        }

        /// <param name="slot">The label's line in its unit's stack, or null for one that stands outside the stack.</param>
        private ActiveNumber StartLabel(Vector3 origin, StackSlot slot, string text, Color color, int fontSize, float now, float lifetime)
        {
            if (active.Count >= MAX_ACTIVE)
            {
                Retire(active[0]);
                active.RemoveAt(0);
            }

            Label label = spare.Count > 0 ? spare.Pop() : CreateLabel();
            label.text = text;
            label.style.color = color;
            label.style.fontSize = fontSize;
            label.style.display = DisplayStyle.Flex;

            var number = new ActiveNumber(label, origin, slot, now, popScale, lifetime);
            active.Add(number);
            Place(number, now);
            return number;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (now - active[i].FadeStartTime >= active[i].Lifetime)
                {
                    Retire(active[i]);
                    active.RemoveAt(i);
                }
                else
                {
                    Place(active[i], now);
                }
            }
        }

        private void Place(ActiveNumber number, float now)
        {
            float riseProgress = Mathf.Clamp01((now - number.StartTime) / number.Lifetime);
            Vector3 world = number.Origin + new Vector3(0f, NumberStack.RiseFraction(riseProgress) * riseDistance, 0f);
            Vector2 panelPosition = RuntimePanelUtils.CameraTransformWorldToPanel(layer.panel, world, worldCamera);
            number.Label.style.left = panelPosition.x;
            number.Label.style.top = panelPosition.y;

            float pop = Mathf.Lerp(number.PopScale, 1f, Mathf.Clamp01((now - number.PopStartTime) / popSeconds));
            number.Label.style.scale = new Scale(new Vector2(pop, pop));

            float fadeProgress = Mathf.Clamp01((now - number.FadeStartTime) / number.Lifetime);
            const float fadeStart = 0.5f;
            number.Label.style.opacity = fadeProgress < fadeStart ? 1f : 1f - (fadeProgress - fadeStart) / (1f - fadeStart);
        }

        private static string FormatText(NumberKind kind, int total)
        {
            switch (kind)
            {
                case NumberKind.Heal:
                case NumberKind.Shield:
                case NumberKind.Gold:
                    return "+" + total;
                case NumberKind.Absorbed:
                    return "(" + total + ")";
                default:
                    return total.ToString();
            }
        }

        private Color ColorFor(NumberKind kind, bool isCrit)
        {
            if (kind == NumberKind.Heal)
            {
                return healColor;
            }

            if (kind == NumberKind.Backstab)
            {
                return backstabColor;
            }

            if (kind == NumberKind.Shield || kind == NumberKind.Absorbed)
            {
                return shieldColor;
            }

            if (kind == NumberKind.Thorns)
            {
                return thornsColor;
            }

            if (kind == NumberKind.Poison)
            {
                return poisonColor;
            }

            if (kind == NumberKind.Burn)
            {
                return burnColor;
            }

            if (kind == NumberKind.Execute)
            {
                return executeColor;
            }

            if (kind == NumberKind.Gold)
            {
                return goldColor;
            }

            if (kind == NumberKind.SuddenDeath)
            {
                return suddenDeathColor;
            }

            return isCrit ? critColor : normalColor;
        }

        private Label CreateLabel()
        {
            var label = new Label { pickingMode = PickingMode.Ignore };
            label.AddToClassList(LABEL_CLASS);
            layer.Add(label);
            return label;
        }

        private void Retire(ActiveNumber number)
        {
            number.IsShowing = false;
            number.Label.style.display = DisplayStyle.None;
            spare.Push(number.Label);
        }

        private sealed class ActiveNumber
        {
            public ActiveNumber(Label label, Vector3 origin, StackSlot slot, float startTime, float popScale, float lifetime)
            {
                Label = label;
                Origin = origin;
                Slot = slot;
                StartTime = startTime;
                FadeStartTime = startTime;
                PopStartTime = startTime;
                PopScale = popScale;
                Lifetime = lifetime;
                IsShowing = true;
            }

            public Label Label { get; }
            public Vector3 Origin { get; }
            public StackSlot Slot { get; }

            /// <summary>Real seconds it takes to rise and fade out.</summary>
            public float Lifetime { get; }

            /// <summary>When the number appeared: its rise runs from here and stops once it has risen.</summary>
            public float StartTime { get; }

            /// <summary>When the number last got a hit: it fades out a lifetime after this.</summary>
            public float FadeStartTime { get; set; }

            public float PopStartTime { get; set; }
            public float PopScale { get; set; }
            public bool IsShowing { get; set; }
        }
    }
}
