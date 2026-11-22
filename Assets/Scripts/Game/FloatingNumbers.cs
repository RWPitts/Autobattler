using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// Damage and healing numbers that pop up over a unit, rise and fade. They are UI Toolkit labels in the
    /// battle document's float layer, placed from world positions each frame, and they run in real time.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class FloatingNumbers : MonoBehaviour
    {
        private const string LAYER_NAME = "float-layer";
        private const string LABEL_CLASS = "floating-number";
        private const int MAX_ACTIVE = 80;

        [Header("Motion")]
        [SerializeField, Min(0.05f), Tooltip("Real seconds a number takes to rise and fade out.")]
        private float lifetimeSeconds = 0.6f;

        [SerializeField, Min(0f), Tooltip("How far a number rises, in world units (a cell is 1).")]
        private float riseDistance = 0.7f;

        [SerializeField, Min(0f), Tooltip("Each number starts this far left or right of the unit's centre at random, in world units, so numbers in a row do not hide each other.")]
        private float sideSpread = 0.2f;

        [SerializeField, Tooltip("How far above the unit's centre a number starts, in world units.")]
        private float startHeight = 0.3f;

        [SerializeField, Min(1f), Tooltip("A number starts this many times its size and shrinks to normal (1 is no pop).")]
        private float popScale = 1.4f;

        [SerializeField, Min(0.01f), Tooltip("Real seconds the pop takes.")]
        private float popSeconds = 0.12f;

        [Header("Look")]
        [SerializeField, Min(1), Tooltip("Font size of a normal damage number and a heal number, in UI pixels on the 1920 x 1080 reference screen.")]
        private int normalFontSize = 34;

        [SerializeField, Min(1), Tooltip("Font size of a crit's number: bigger than a normal one.")]
        private int critFontSize = 58;

        [SerializeField, Tooltip("Colour of a normal damage number.")]
        private Color normalColor = new Color(1f, 1f, 1f, 1f);

        [SerializeField, Tooltip("Colour of a crit's number.")]
        private Color critColor = new Color(1f, 0.85f, 0.1f, 1f);

        [SerializeField, Tooltip("Colour of a heal number.")]
        private Color healColor = new Color(0.35f, 1f, 0.45f, 1f);

        private readonly List<ActiveNumber> active = new List<ActiveNumber>();
        private readonly Stack<Label> spare = new Stack<Label>();
        private VisualElement layer;
        private Camera worldCamera;

        private void Start()
        {
            layer = GetComponent<UIDocument>().rootVisualElement.Q(LAYER_NAME);
            worldCamera = Camera.main;
        }

        public void ShowDamage(Vector3 worldPosition, int amount, bool isCrit)
        {
            Show(worldPosition, amount.ToString(), isCrit ? critColor : normalColor, isCrit ? critFontSize : normalFontSize);
        }

        public void ShowHeal(Vector3 worldPosition, int amount)
        {
            Show(worldPosition, "+" + amount, healColor, normalFontSize);
        }

        public void Clear()
        {
            foreach (ActiveNumber number in active)
            {
                Retire(number.Label);
            }

            active.Clear();
        }

        private void Show(Vector3 worldPosition, string text, Color color, int fontSize)
        {
            if (layer == null)
            {
                return;
            }

            if (active.Count >= MAX_ACTIVE)
            {
                Retire(active[0].Label);
                active.RemoveAt(0);
            }

            Label label = spare.Count > 0 ? spare.Pop() : CreateLabel();
            label.text = text;
            label.style.color = color;
            label.style.fontSize = fontSize;
            label.style.display = DisplayStyle.Flex;
            float sideOffset = Random.Range(-sideSpread, sideSpread);
            Vector3 origin = worldPosition + new Vector3(sideOffset, startHeight, 0f);
            active.Add(new ActiveNumber(label, origin, Time.unscaledTime));
            Place(active[active.Count - 1], Time.unscaledTime);
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (now - active[i].StartTime >= lifetimeSeconds)
                {
                    Retire(active[i].Label);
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
            float age = now - number.StartTime;
            float progress = Mathf.Clamp01(age / lifetimeSeconds);
            float rise = 1f - (1f - progress) * (1f - progress);
            Vector3 world = number.Origin + new Vector3(0f, rise * riseDistance, 0f);
            Vector2 panelPosition = RuntimePanelUtils.CameraTransformWorldToPanel(layer.panel, world, worldCamera);
            number.Label.style.left = panelPosition.x;
            number.Label.style.top = panelPosition.y;

            float pop = Mathf.Lerp(popScale, 1f, Mathf.Clamp01(age / popSeconds));
            number.Label.style.scale = new Scale(new Vector2(pop, pop));
            float fadeStart = 0.5f;
            number.Label.style.opacity = progress < fadeStart ? 1f : 1f - (progress - fadeStart) / (1f - fadeStart);
        }

        private Label CreateLabel()
        {
            var label = new Label { pickingMode = PickingMode.Ignore };
            label.AddToClassList(LABEL_CLASS);
            layer.Add(label);
            return label;
        }

        private void Retire(Label label)
        {
            label.style.display = DisplayStyle.None;
            spare.Push(label);
        }

        private readonly struct ActiveNumber
        {
            public ActiveNumber(Label label, Vector3 origin, float startTime)
            {
                Label = label;
                Origin = origin;
                StartTime = startTime;
            }

            public Label Label { get; }
            public Vector3 Origin { get; }
            public float StartTime { get; }
        }
    }
}
