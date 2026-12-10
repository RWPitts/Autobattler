using System;
using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>How the map looks and how its feedback plays: the roads' looks, the pulse of the stops you can pick, and the arrival at a stop.</summary>
    [Serializable]
    public sealed class MapSettings
    {
        [Header("Roads (every road)")]
        [SerializeField, Tooltip("The dark grass edge under every road ahead of you or on your path (the Environment pack's road edge, at the backdrop's tint).")]
        private RoadStroke roadDirt = new RoadStroke(new Color(0.2f, 0.27f, 0.16f, 1f), 20f);

        [SerializeField, Tooltip("The dark grass edge under a road left behind and not taken.")]
        private RoadStroke behindRoadDirt = new RoadStroke(new Color(0.2f, 0.27f, 0.16f, 0.45f), 18f);

        [SerializeField, Tooltip("The dirt bed of every road ahead of you or on your path, over its dark edge (the Environment pack's road dirt, at the backdrop's tint).")]
        private RoadStroke roadBed = new RoadStroke(new Color(0.565f, 0.451f, 0.357f, 1f), 16f);

        [SerializeField, Tooltip("The dirt bed of a road left behind and not taken.")]
        private RoadStroke behindRoadBed = new RoadStroke(new Color(0.565f, 0.451f, 0.357f, 0.45f), 14f);

        [Header("Roads behind and ahead")]
        [SerializeField, Tooltip("The faint worn specks along a road left behind and not taken.")]
        private RoadDots behindDots = new RoadDots(new Color(0.42f, 0.33f, 0.25f, 0.25f), 2.6f, 13f);

        [SerializeField, Tooltip("The worn specks along a road still ahead.")]
        private RoadDots aheadDots = new RoadDots(new Color(0.42f, 0.33f, 0.25f, 0.6f), 3f, 13f);

        [SerializeField, Min(0f), Tooltip("Points from a road's start to its first dot, so the dots begin outside the stop.")]
        private float dotTrimStart = 24f;

        [SerializeField, Min(0f), Tooltip("Points from a road's end back to where its dots stop, so they end outside the stop.")]
        private float dotTrimEnd = 28f;

        [SerializeField, Min(0f), Tooltip("Points from the boss's centre back to where the dots and dashes of a road into it stop (the boss is bigger than a stop).")]
        private float bossTrimEnd = 60f;

        [Header("Your path")]
        [SerializeField, Tooltip("The dark outline of the roads you walked.")]
        private RoadStroke pathInk = new RoadStroke(new Color(0.24f, 0.16f, 0.1f, 1f), 14f);

        [SerializeField, Tooltip("The gold line of the roads you walked, over their outline.")]
        private RoadStroke pathGold = new RoadStroke(new Color(0.949f, 0.702f, 0.239f, 1f), 9f);

        [SerializeField, Tooltip("The thin shine down the middle of the gold line.")]
        private RoadStroke pathShine = new RoadStroke(new Color(1f, 0.89f, 0.604f, 0.8f), 2.4f);

        [Header("Roads you can take now")]
        [SerializeField, Tooltip("The dark outline of the dashes on a road you can take now.")]
        private RoadStroke openInk = new RoadStroke(new Color(0.24f, 0.16f, 0.1f, 1f), 12f);

        [SerializeField, Tooltip("The gold of the dashes on a road you can take now, over their outline.")]
        private RoadStroke openGold = new RoadStroke(new Color(1f, 0.827f, 0.431f, 1f), 6.5f);

        [SerializeField, Min(1f), Tooltip("Points along the road of one dash.")]
        private float openDashLength = 16f;

        [SerializeField, Min(1f), Tooltip("Points along the road between two dashes.")]
        private float openGapLength = 14f;

        [SerializeField, Min(0f), Tooltip("Points from the road's start to its first dash, so the dashes begin outside your stop.")]
        private float openTrimStart = 34f;

        [SerializeField, Min(0f), Tooltip("Points from the road's end back to where its dashes stop, so they end outside the stop you can pick.")]
        private float openTrimEnd = 40f;

        [Header("Stops you can pick")]
        [SerializeField, Min(0.1f), Tooltip("Real seconds of one pulse of the stops you can pick.")]
        private float pulsePeriodSeconds = 1.2f;

        [SerializeField, Min(1f), Tooltip("How much bigger than its size a stop swells in each pulse (1.12 is 12 percent).")]
        private float pulseScale = 1.12f;

        [Header("Arriving at a stop")]
        [SerializeField, Min(0.05f), Tooltip("Real seconds the road takes to fill in with your path's gold on the way to the stop you picked.")]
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

        [Header("Hover card")]
        [SerializeField, Min(0f), Tooltip("Pixels between the hovered stop's box and its card.")]
        private float previewGap = 30f;

        [SerializeField, Min(0f), Tooltip("Pixels the hover card keeps from the screen's edges.")]
        private float previewMargin = 16f;

        [SerializeField, Min(0f), Tooltip("Pixels the hover card's pointer keeps from the card's top and bottom.")]
        private float previewArrowInset = 34f;

        [Header("Units")]
        [SerializeField, Tooltip("The tint of the enemy units' shapes in the previews.")]
        private Color enemyColor = new Color(1f, 0.35f, 0.35f, 1f);

        [SerializeField, Tooltip("The tint of your units' shapes in the panels.")]
        private Color playerColor = new Color(0.3f, 0.55f, 1f, 1f);

        public RoadStroke RoadDirt => roadDirt;
        public RoadStroke BehindRoadDirt => behindRoadDirt;
        public RoadStroke RoadBed => roadBed;
        public RoadStroke BehindRoadBed => behindRoadBed;
        public RoadDots BehindDots => behindDots;
        public RoadDots AheadDots => aheadDots;
        public float DotTrimStart => dotTrimStart;
        public float DotTrimEnd => dotTrimEnd;
        public float BossTrimEnd => bossTrimEnd;
        public RoadStroke PathInk => pathInk;
        public RoadStroke PathGold => pathGold;
        public RoadStroke PathShine => pathShine;
        public RoadStroke OpenInk => openInk;
        public RoadStroke OpenGold => openGold;
        public float OpenDashLength => openDashLength;
        public float OpenGapLength => openGapLength;
        public float OpenTrimStart => openTrimStart;
        public float OpenTrimEnd => openTrimEnd;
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
        public float PreviewGap => previewGap;
        public float PreviewMargin => previewMargin;
        public float PreviewArrowInset => previewArrowInset;
        public Color EnemyColor => enemyColor;
        public Color PlayerColor => playerColor;
    }

    /// <summary>
    /// The map of the run on one fixed canvas, crossed from the start on the left to the boss on the right: a place per stop
    /// (its kind's picture standing on the realm), the curved roads between them (your path in gold, the roads you can take now dashed), your
    /// position, the stops you visited or passed by, and the stops you can pick pulsing. Hovering a stop shows its enemy team;
    /// clicking one you can pick hands it to the screen. It only reads the run; <see cref="PlayArrival"/> is the picture of
    /// moving to a stop.
    /// </summary>
    public sealed class MapView
    {
        private const string STOP_CLASS = "stop";
        private const string RING_CLASS = "stop-ring";
        private const string RING_GOLD_CLASS = "stop-ring-gold";
        private const string PLACE_CLASS = "stop-place";
        private const string TOKEN_CLASS = "stop-token";
        private const string CHECK_CLASS = "stop-check";
        private const string BOSS_CLASS = "stop--boss";
        private const string PASSED_CLASS = "stop--passed";
        private const string VISITED_CLASS = "stop--visited";
        private const string REACHABLE_CLASS = "stop--reachable";
        private const string CURRENT_CLASS = "stop--current";
        private const float ARRIVAL_RING_SECONDS = 0.5f;
        private const float ARRIVAL_RING_THICKNESS = 5f;

        private readonly VisualElement canvas;
        private readonly MapRoadsLayer roadsLayer;
        private readonly ShardEmbers embers = new ShardEmbers();
        private readonly Dictionary<StopId, Button> buttons = new Dictionary<StopId, Button>();
        private readonly MapSettings settings;
        private readonly MapLayoutSettings layoutSettings;
        private readonly EnemyPreview preview;
        private readonly PanelEffects effects;
        private readonly SoundPlayer sounds;
        private readonly Action<StopId> onStopChosen;
        private RunState run;
        private MapLayout layout;
        private MapRoads roads;
        private IVisualElementScheduledItem pulse;

        /// <param name="canvas">The map canvas (the element named "map-canvas"), which the stops and roads are drawn on.</param>
        public MapView(VisualElement canvas, MapSettings settings, MapLayoutSettings layoutSettings, EnemyPreview preview, PanelEffects effects, SoundPlayer sounds, Action<StopId> onStopChosen)
        {
            this.canvas = canvas;
            roadsLayer = new MapRoadsLayer(settings);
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
            roads = new MapRoads(run.Map, layout);
            canvas.Clear();
            buttons.Clear();
            canvas.Add(embers);
            canvas.Add(roadsLayer);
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

        /// <summary>Redraws the stops' states and the roads from the run.</summary>
        public void Refresh()
        {
            if (run == null)
            {
                return;
            }

            IReadOnlyList<StopId> choices = run.Choices;
            StopId? current = run.Position;
            int currentFloor = current.HasValue ? current.Value.Floor : 0;
            bool anyReachable = false;
            foreach (KeyValuePair<StopId, Button> pair in buttons)
            {
                StopId id = pair.Key;
                bool isReachable = Contains(choices, id);
                anyReachable |= isReachable;
                Button button = pair.Value;
                button.EnableInClassList(REACHABLE_CLASS, isReachable);
                bool isCurrent = current.HasValue && current.Value == id;
                bool isOnPath = Contains(run.Path, id);
                button.EnableInClassList(CURRENT_CLASS, isCurrent);
                button.EnableInClassList(VISITED_CLASS, isOnPath && !isCurrent);
                button.EnableInClassList(PASSED_CLASS, !isOnPath && id.Floor <= currentFloor);
            }

            roadsLayer.SetRoads(BuildRoads());
            UpdatePulse(anyReachable);
        }

        /// <summary>
        /// The picture of moving to a stop: the road from where the player was (or the start) fills in with the path's gold, a
        /// sound, and the stop pulses with a ring and particles. The run has already moved. <paramref name="done"/> runs when it
        /// is over.
        /// </summary>
        public void PlayArrival(StopId? from, StopId to, Action done)
        {
            MapRoad road = roads.Find(from, to);
            sounds?.Play(SoundCue.StopArrive);
            PanelTween.Run(
                canvas,
                settings.ArrivalFillSeconds,
                progress => roadsLayer.SetRoads(BuildRoads(road, Easing.OutCubic(progress))),
                () =>
                {
                    roadsLayer.SetRoads(BuildRoads());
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
                AddPart(button, "stop-boss-glow");
            }

            AddPart(button, PLACE_CLASS);
            VisualElement ring = AddPart(button, RING_CLASS);
            AddPart(ring, RING_GOLD_CLASS);
            AddPart(button, TOKEN_CLASS);
            AddPart(button, CHECK_CLASS);

            float size = layout.DiameterOf(stop.Id);
            Vector2 center = layout.CenterOf(stop.Id, stopsOnFloor);
            button.style.left = center.x - size / 2f;
            button.style.top = center.y - size / 2f;

            StopId id = stop.Id;
            button.clicked += () => Choose(id);
            button.RegisterCallback<PointerEnterEvent>(_ => preview.ShowStop(stop, button.worldBound));
            button.RegisterCallback<PointerLeaveEvent>(_ => preview.Hide());
            buttons[id] = button;
            return button;
        }

        /// <summary>Adds one drawn part of a stop (its ring, place, party token or check badge); the USS shows each in its states.</summary>
        private static VisualElement AddPart(VisualElement parent, string styleClass)
        {
            var part = new VisualElement { pickingMode = PickingMode.Ignore };
            part.AddToClassList(styleClass);
            parent.Add(part);
            return part;
        }

        private void Choose(StopId id)
        {
            if (IsInputOpen && Contains(run.Choices, id))
            {
                onStopChosen(id);
            }
        }

        /// <summary>Every road with its look; <paramref name="filling"/>, if any, has only that much of its pattern drawn.</summary>
        private List<DrawnRoad> BuildRoads(MapRoad filling = null, float fill = 1f)
        {
            var drawn = new List<DrawnRoad>(roads.All.Count);
            foreach (MapRoad road in roads.All)
            {
                drawn.Add(new DrawnRoad(road, LookOf(road), road == filling ? fill : 1f));
            }

            return drawn;
        }

        private MapRoadLook LookOf(MapRoad road)
        {
            if (IsOnPath(road))
            {
                return MapRoadLook.Path;
            }

            if (road.From == run.Position && Contains(run.Choices, road.To))
            {
                return MapRoadLook.Open;
            }

            int currentFloor = run.Position.HasValue ? run.Position.Value.Floor : 0;
            return road.To.Floor <= currentFloor ? MapRoadLook.Behind : MapRoadLook.Ahead;
        }

        /// <summary>Whether the player walked this road: its two ends follow each other in the path (the start before the first stop).</summary>
        private bool IsOnPath(MapRoad road)
        {
            IReadOnlyList<StopId> path = run.Path;
            for (int i = 0; i < path.Count; i++)
            {
                StopId? previous = i == 0 ? (StopId?)null : path[i - 1];
                if (path[i] == road.To && previous == road.From)
                {
                    return true;
                }
            }

            return false;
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
