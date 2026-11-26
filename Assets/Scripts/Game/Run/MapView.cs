using System;
using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>How the map looks and how its feedback plays: link colours, the pulse of the stops you can pick, and the arrival at a stop.</summary>
    [Serializable]
    public sealed class MapSettings
    {
        [Header("Links")]
        [SerializeField, Tooltip("A link between two stops that cannot be taken now.")]
        private Color dimLinkColor = new Color(0.36f, 0.34f, 0.58f, 1f);

        [SerializeField, Min(1f), Tooltip("Pixels across of a link that cannot be taken now.")]
        private float dimLinkWidth = 3f;

        [SerializeField, Tooltip("A link you can take now (from your stop to the stops you can pick).")]
        private Color openLinkColor = new Color(0.949f, 0.702f, 0.239f, 0.9f);

        [SerializeField, Min(1f), Tooltip("Pixels across of a link you can take now.")]
        private float openLinkWidth = 5f;

        [SerializeField, Tooltip("The link as it fills in on arriving at a stop.")]
        private Color arrivalLinkColor = new Color(1f, 0.945f, 0.839f, 1f);

        [SerializeField, Min(1f), Tooltip("Pixels across of the link as it fills in.")]
        private float arrivalLinkWidth = 7f;

        [Header("Stops you can pick")]
        [SerializeField, Min(0.1f), Tooltip("Real seconds of one pulse of the stops you can pick.")]
        private float pulsePeriodSeconds = 1.2f;

        [SerializeField, Min(1f), Tooltip("How much bigger than its size a stop swells in each pulse (1.12 is 12 percent).")]
        private float pulseScale = 1.12f;

        [Header("Arriving at a stop")]
        [SerializeField, Min(0.05f), Tooltip("Real seconds the link takes to fill in on the way to the stop you picked.")]
        private float arrivalFillSeconds = 0.45f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds of the pulse of the stop you arrive at.")]
        private float arrivalPulseSeconds = 0.4f;

        [SerializeField, Min(1f), Tooltip("How much bigger than its size the stop you arrive at swells.")]
        private float arrivalPulseScale = 1.45f;

        [SerializeField, Min(0), Tooltip("Particles thrown out of the stop you arrive at.")]
        private int arrivalBurstCount = 14;

        [SerializeField, Min(0f), Tooltip("Pixels per second of the fastest arrival particle.")]
        private float arrivalBurstSpeed = 210f;

        [SerializeField, Min(1f), Tooltip("Pixels across of an arrival particle.")]
        private float arrivalBurstSize = 8f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds an arrival particle lasts.")]
        private float arrivalBurstSeconds = 0.6f;

        [SerializeField, Tooltip("The colour of the arrival particles and ring.")]
        private Color arrivalColor = new Color(1f, 0.827f, 0.431f, 1f);

        [SerializeField, Min(1f), Tooltip("Pixels across the ring around the stop grows to.")]
        private float arrivalRingSize = 130f;

        [Header("Scrolling")]
        [SerializeField, Range(0f, 1f), Tooltip("Where the map keeps your place in the view, as a fraction of the view's height from the bottom (0.35 is a third of the way up), so more of what lies ahead is in view.")]
        private float scrollFocusFromBottom = 0.35f;

        [SerializeField, Min(0.05f), Tooltip("Real seconds the map takes to glide up to the next floor after you pick a stop.")]
        private float scrollSeconds = 0.6f;

        [SerializeField, Min(1f), Tooltip("Points the map scrolls on each click of the mouse wheel. The map ignores how big the wheel's own reading is, which depends on the platform and the input backend.")]
        private float wheelScrollStep = 150f;

        [Header("Units")]
        [SerializeField, Tooltip("The tint of the enemy units' shapes in the previews.")]
        private Color enemyColor = new Color(1f, 0.35f, 0.35f, 1f);

        [SerializeField, Tooltip("The tint of your units' shapes in the panels.")]
        private Color playerColor = new Color(0.3f, 0.55f, 1f, 1f);

        public Color DimLinkColor => dimLinkColor;
        public float DimLinkWidth => dimLinkWidth;
        public Color OpenLinkColor => openLinkColor;
        public float OpenLinkWidth => openLinkWidth;
        public Color ArrivalLinkColor => arrivalLinkColor;
        public float ArrivalLinkWidth => arrivalLinkWidth;
        public float PulsePeriodSeconds => pulsePeriodSeconds;
        public float PulseScale => pulseScale;
        public float ArrivalFillSeconds => arrivalFillSeconds;
        public float ArrivalPulseSeconds => arrivalPulseSeconds;
        public float ArrivalPulseScale => arrivalPulseScale;
        public int ArrivalBurstCount => arrivalBurstCount;
        public float ArrivalBurstSpeed => arrivalBurstSpeed;
        public float ArrivalBurstSize => arrivalBurstSize;
        public float ArrivalBurstSeconds => arrivalBurstSeconds;
        public Color ArrivalColor => arrivalColor;
        public float ArrivalRingSize => arrivalRingSize;
        public float ScrollFocusFromBottom => scrollFocusFromBottom;
        public float ScrollSeconds => scrollSeconds;
        public float WheelScrollStep => wheelScrollStep;
        public Color EnemyColor => enemyColor;
        public Color PlayerColor => playerColor;
    }

    /// <summary>
    /// The map of the run, 14 floors from the bottom up in a scroll view: a marker per stop (its kind's shape), the links
    /// between them, your position, and the stops you can pick pulsing. Hovering a stop shows its enemy team; clicking one you
    /// can pick hands it to the screen. It only reads the run; <see cref="PlayArrival"/> is the picture of moving to a stop and
    /// <see cref="FollowPlayer"/> scrolls to where the player is.
    /// </summary>
    public sealed class MapView
    {
        private const string STOP_CLASS = "stop";
        private const string ICON_CLASS = "stop-icon";
        private const string BOSS_CLASS = "stop--boss";
        private const string PASSED_CLASS = "stop--passed";
        private const string REACHABLE_CLASS = "stop--reachable";
        private const string CURRENT_CLASS = "stop--current";
        private const float ARRIVAL_RING_SECONDS = 0.5f;
        private const float ARRIVAL_RING_THICKNESS = 5f;

        private readonly VisualElement canvas;
        private readonly MapScroller scroller;
        private readonly MapLinksLayer links = new MapLinksLayer();
        private readonly Dictionary<StopId, Button> buttons = new Dictionary<StopId, Button>();
        private readonly MapSettings settings;
        private readonly MapLayoutSettings layoutSettings;
        private readonly EnemyPreview preview;
        private readonly PanelEffects effects;
        private readonly SoundPlayer sounds;
        private readonly Action<StopId> onStopChosen;
        private RunState run;
        private MapLayout layout;
        private IVisualElementScheduledItem pulse;
        private MapLine? arrival;

        /// <param name="scroll">The scroll view that holds the map canvas (the element named "map-canvas").</param>
        public MapView(ScrollView scroll, MapSettings settings, MapLayoutSettings layoutSettings, EnemyPreview preview, PanelEffects effects, SoundPlayer sounds, Action<StopId> onStopChosen)
        {
            canvas = scroll.Q("map-canvas");
            scroller = new MapScroller(scroll, canvas, settings);
            this.settings = settings;
            this.layoutSettings = layoutSettings;
            this.preview = preview;
            this.effects = effects;
            this.sounds = sounds;
            this.onStopChosen = onStopChosen;
        }

        /// <summary>Whether a stop can be clicked right now (false while an arrival plays).</summary>
        public bool IsInputOpen { get; set; } = true;

        /// <summary>Lays the stops of a run's map out. Call once per run.</summary>
        public void Build(RunState newRun)
        {
            run = newRun;
            layout = new MapLayout(layoutSettings, run.Map.FloorCount);
            canvas.style.width = layout.Width;
            canvas.style.height = layout.Height;
            scroller.Reset();
            canvas.Clear();
            buttons.Clear();
            canvas.Add(links);
            for (int floor = 1; floor <= run.Map.FloorCount; floor++)
            {
                IReadOnlyList<MapStop> stops = run.Map.Floor(floor);
                foreach (MapStop stop in stops)
                {
                    canvas.Add(BuildStop(stop, stops.Count));
                }
            }

            preview.ShowBoss(run.Map);
            Refresh();
        }

        /// <summary>
        /// Scrolls the map so the player's floor and the one above it (the stops to pick from) are in view. The first call after
        /// <see cref="Build"/> jumps there; later ones glide, so the map follows the player upward.
        /// </summary>
        public void FollowPlayer()
        {
            if (run == null)
            {
                return;
            }

            int floor = run.Position.HasValue ? run.Position.Value.Floor : 0;
            float focusY = (layout.FloorY(floor) + layout.FloorY(Mathf.Min(floor + 1, run.Map.FloorCount))) / 2f;
            scroller.Follow(focusY);
        }

        /// <summary>Redraws the stops' states and the links from the run.</summary>
        public void Refresh()
        {
            if (run == null)
            {
                return;
            }

            IReadOnlyList<StopId> choices = run.Choices;
            StopId? current = run.Position;
            bool anyReachable = false;
            foreach (KeyValuePair<StopId, Button> pair in buttons)
            {
                StopId id = pair.Key;
                bool isReachable = Contains(choices, id);
                anyReachable |= isReachable;
                Button button = pair.Value;
                button.EnableInClassList(REACHABLE_CLASS, isReachable);
                button.EnableInClassList(CURRENT_CLASS, current.HasValue && current.Value == id);
                button.EnableInClassList(PASSED_CLASS, current.HasValue && id.Floor <= current.Value.Floor && current.Value != id);
            }

            links.SetLines(BuildLines(choices, current));
            UpdatePulse(anyReachable);
        }

        /// <summary>
        /// The picture of moving to a stop: the link from where the player was (or the start) fills in, a sound, and the stop
        /// pulses with a ring and particles. <paramref name="done"/> runs when it is over.
        /// </summary>
        public void PlayArrival(StopId? from, StopId to, Action done)
        {
            Vector2 start = from.HasValue ? CenterOf(from.Value) : layout.StartPoint;
            Vector2 end = CenterOf(to);
            sounds?.Play(SoundCue.StopArrive);
            PanelTween.Run(
                canvas,
                settings.ArrivalFillSeconds,
                progress =>
                {
                    arrival = new MapLine(start, end, settings.ArrivalLinkColor, settings.ArrivalLinkWidth, Easing.OutCubic(progress));
                    links.SetLines(BuildLines(run.Choices, run.Position, arrival));
                },
                () =>
                {
                    arrival = null;
                    Button stop = buttons[to];
                    PanelMotion.Pulse(stop, settings.ArrivalPulseSeconds, settings.ArrivalPulseScale);
                    Vector2 center = stop.worldBound.center;
                    effects.Burst(center, settings.ArrivalColor, settings.ArrivalBurstCount, settings.ArrivalBurstSpeed, settings.ArrivalBurstSize, settings.ArrivalBurstSeconds);
                    effects.Ring(center, stop.worldBound.width, settings.ArrivalRingSize, settings.ArrivalColor, ARRIVAL_RING_SECONDS, ARRIVAL_RING_THICKNESS);
                    canvas.schedule.Execute(() => done?.Invoke()).StartingIn((long)(settings.ArrivalPulseSeconds * 1000f));
                });
        }

        private Button BuildStop(MapStop stop, int stopsOnFloor)
        {
            var button = new Button();
            button.AddToClassList(STOP_CLASS);
            button.AddToClassList(StopKinds.StyleClassOf(stop.Type));
            bool isBoss = stop.Type == StopType.Boss;
            if (isBoss)
            {
                button.AddToClassList(BOSS_CLASS);
            }

            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList(ICON_CLASS);
            button.Add(icon);

            float size = layout.DiameterOf(stop.Id);
            Vector2 center = layout.CenterOf(stop.Id, stopsOnFloor);
            button.style.left = center.x - size / 2f;
            button.style.top = center.y - size / 2f;

            StopId id = stop.Id;
            button.clicked += () => Choose(id);
            button.RegisterCallback<PointerEnterEvent>(_ => preview.ShowStop(stop));
            button.RegisterCallback<PointerLeaveEvent>(_ => preview.Hide());
            buttons[id] = button;
            return button;
        }

        private void Choose(StopId id)
        {
            if (IsInputOpen && Contains(run.Choices, id))
            {
                onStopChosen(id);
            }
        }

        private List<MapLine> BuildLines(IReadOnlyList<StopId> choices, StopId? current, MapLine? extra = null)
        {
            var lines = new List<MapLine>();
            Color dim = settings.DimLinkColor;
            Color open = settings.OpenLinkColor;
            for (int index = 0; index < run.Map.Floor(1).Count; index++)
            {
                var id = new StopId(1, index);
                bool isOpen = !current.HasValue && Contains(choices, id);
                lines.Add(new MapLine(layout.StartPoint, CenterOf(id), isOpen ? open : dim, isOpen ? settings.OpenLinkWidth : settings.DimLinkWidth));
            }

            for (int floor = 1; floor < run.Map.FloorCount; floor++)
            {
                foreach (MapStop stop in run.Map.Floor(floor))
                {
                    foreach (StopId link in stop.Links)
                    {
                        bool isOpen = current.HasValue && current.Value == stop.Id && Contains(choices, link);
                        lines.Add(new MapLine(CenterOf(stop.Id), CenterOf(link), isOpen ? open : dim, isOpen ? settings.OpenLinkWidth : settings.DimLinkWidth));
                    }
                }
            }

            if (extra.HasValue)
            {
                lines.Add(extra.Value);
            }

            return lines;
        }

        private Vector2 CenterOf(StopId id)
        {
            return layout.CenterOf(id, run.Map.Floor(id.Floor).Count);
        }

        private void UpdatePulse(bool anyReachable)
        {
            if (!anyReachable)
            {
                pulse?.Pause();
                pulse = null;
                foreach (Button button in buttons.Values)
                {
                    button.style.scale = StyleKeyword.Null;
                }

                return;
            }

            pulse ??= canvas.schedule.Execute(Pulse).Every(16);
        }

        private void Pulse()
        {
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * 2f * Mathf.PI / settings.PulsePeriodSeconds);
            var scale = new Scale(Vector3.one * Mathf.Lerp(1f, settings.PulseScale, wave));
            foreach (StopId id in run.Choices)
            {
                if (buttons.TryGetValue(id, out Button button))
                {
                    button.style.scale = scale;
                }
            }
        }

        private static bool Contains(IReadOnlyList<StopId> list, StopId id)
        {
            foreach (StopId entry in list)
            {
                if (entry == id)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
