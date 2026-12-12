using System;
using System.Collections.Generic;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Plays one finished fight on the battle screen: spawns the units, then plays the event list back on a clock that
    /// the speed buttons scale. A hit-stop pauses that clock for a moment of real time. <see cref="Replay"/> plays the
    /// same result again from the starting board and <see cref="Stop"/> clears the fight away.
    /// </summary>
    public sealed class BattlePlayback : MonoBehaviour
    {
        [Header("Fight")]
        [SerializeField, Min(0f), Tooltip("Real seconds to show the starting board before the fight begins, and again before a replay.")]
        private float startDelaySeconds = 1f;

        [SerializeField, Min(0.01f), Tooltip("Seconds a ranged attack's projectile flies, at 1x speed. The hit shows when it lands.")]
        private float projectileSeconds = 0.15f;

        [SerializeField, Min(0f), Tooltip("Seconds, at 1x speed, a character's attack or cast animation starts before its shot leaves or its blow lands, so the clip's own release or hit comes on that moment.")]
        private float actionLeadSeconds = 0.3f;

        [SerializeField, Min(0.1f), Tooltip("How close to a unit, in cells, a click must land to pick it for the inspector.")]
        private float pickRadius = 0.5f;

        [Header("Scene references")]
        [SerializeField, Tooltip("The prefab spawned for every unit.")]
        private UnitView unitPrefab;

        [SerializeField, Tooltip("Parent object for the spawned units.")]
        private Transform unitsRoot;

        [SerializeField, Tooltip("Flies the ranged units' projectiles.")]
        private ProjectileLauncher projectiles;

        [SerializeField, Tooltip("Sounds, numbers, particles, screen shake and hit-stop.")]
        private BattleEffects effects;

        [Header("Look")]
        [SerializeField, Tooltip("Body colour of team A, the player's side.")]
        private Color teamAColor = new Color(0.3f, 0.55f, 1f, 1f);

        [SerializeField, Tooltip("Body colour of team B, the enemy side.")]
        private Color teamBColor = new Color(1f, 0.35f, 0.35f, 1f);

        [SerializeField, Tooltip("The look of the thornbush a fallen Druid leaves (Druid trait), whoever the Druid was.")]
        private UnitAsset thornbush;

        private readonly List<UnitView> views = new List<UnitView>();
        private readonly List<Cell> startCells = new List<Cell>();
        private readonly List<UnitEffects> looks = new List<UnitEffects>();
        private BattleResult result;
        private CapstoneCatalogAsset capstones;
        private PlaybackDirector director;
        private float delayLeft;
        private float hitStopLeft;
        private float clock;

        /// <summary>Raised when the fight's last event has played, with the result that was played.</summary>
        public event Action<BattleResult> OnFightEnded;

        /// <summary>Raised when a replay starts.</summary>
        public event Action OnReplayStarted;

        /// <summary>How many fight seconds pass per real second: 1, 2 or 4.</summary>
        public float Speed { get; private set; } = 1f;

        public Color TeamAColor => teamAColor;
        public Color TeamBColor => teamBColor;

        public bool TryGetPortrait(int unitId, out Sprite portrait, out Color tint)
        {
            if (unitId >= 0 && unitId < views.Count)
            {
                UnitView view = views[unitId];
                portrait = view.PortraitSprite;
                tint = view.IconTint;
                return portrait != null;
            }

            portrait = null;
            tint = Color.white;
            return false;
        }

        /// <summary>True while the fight is paused: its clock, its start delay and its hit-stop stand still (feedback already in the air finishes on its own).</summary>
        public bool IsPaused { get; private set; }

        public void SetSpeed(float speed)
        {
            Speed = speed;
        }

        /// <summary>Stops or restarts the fight's clock. Paused or not, the fight carries on from exactly where it was.</summary>
        public void SetPaused(bool isPaused)
        {
            IsPaused = isPaused;
        }

        /// <summary>
        /// Puts the fight's units on their starting cells and plays it. <paramref name="starts"/> is in unit-id order: team A, then
        /// team B, one for each unit placed before the fight. A unit grown during it (a treant) waits hidden until it appears.
        /// <paramref name="capstoneNames"/> names the capstones that act in the fight (null: their tells show no name).
        /// </summary>
        public void Play(BattleResult fightResult, IReadOnlyList<UnitStart> starts, CapstoneCatalogAsset capstoneNames)
        {
            if (starts.Count != PlacedCount(fightResult))
            {
                throw new ArgumentException("There must be one start for each unit placed before the fight.", nameof(starts));
            }

            Stop();
            result = fightResult;
            capstones = capstoneNames;
            SpawnUnits(starts);
            BeginPlayback();
        }

        /// <summary>Plays the same result again: every unit goes back to its starting cell and the clock restarts.</summary>
        public void Replay()
        {
            foreach (UnitView view in views)
            {
                view.ResetToStart();
            }

            projectiles.Clear();
            effects.Clear();
            BeginPlayback();
            OnReplayStarted?.Invoke();
        }

        /// <summary>Finds the unit standing nearest a world point, within <see cref="pickRadius"/> cells, among those still on the board.</summary>
        public bool TryPickUnit(Vector3 world, out FightUnitInfo unit)
        {
            int nearest = -1;
            float nearestDistance = pickRadius * BoardLayout.UNIT_SIZE;
            for (int i = 0; i < views.Count; i++)
            {
                float distance = Vector2.Distance(views[i].Position, world);
                if (views[i].IsOnField && distance <= nearestDistance)
                {
                    nearest = i;
                    nearestDistance = distance;
                }
            }

            if (nearest < 0 || result == null)
            {
                unit = default;
                return false;
            }

            UnitFinalState state = result.Units[nearest];
            unit = new FightUnitInfo(state.Definition, state.Rank, views[nearest].PortraitSprite, views[nearest].IconTint, state.Team == Team.TeamB, state.IsSummoned);
            return true;
        }

        /// <summary>The player's unit that started the fight on this board cell gets a rank-up flourish: sparkles, a sound and the stats gained where it stands or fell, and if it is still standing its badge shows the new rank and pops.</summary>
        public void RankUp(Cell boardCell, LevelUpSummary levelUp)
        {
            for (int i = 0; i < views.Count; i++)
            {
                if (result.Units[i].Team == Team.TeamA && !result.Units[i].IsSummoned && startCells[i] == boardCell)
                {
                    effects.RankUp(views[i], levelUp);
                    return;
                }
            }
        }

        /// <summary>Removes the fight from the screen: its units, projectiles and feedback.</summary>
        public void Stop()
        {
            director = null;
            result = null;
            foreach (UnitView view in views)
            {
                Destroy(view.gameObject);
            }

            views.Clear();
            startCells.Clear();
            looks.Clear();
            projectiles.Clear();
            effects.Clear();
        }

        private void OnEnable()
        {
            effects.OnHitStop += HitStop;
        }

        private void OnDisable()
        {
            effects.OnHitStop -= HitStop;
        }

        private void Update()
        {
            if (director == null || IsPaused)
            {
                return;
            }

            if (delayLeft > 0f)
            {
                delayLeft -= Time.deltaTime;
                return;
            }

            if (hitStopLeft > 0f)
            {
                hitStopLeft -= Time.unscaledDeltaTime;
                return;
            }

            clock += Time.deltaTime * Speed;
            director.Advance(clock);
            AdvanceViews();
        }

        private void BeginPlayback()
        {
            director = new PlaybackDirector(result, views, looks, projectiles, effects, projectileSeconds, actionLeadSeconds, capstones);
            director.OnFightEnded += () => OnFightEnded?.Invoke(result);
            clock = 0f;
            hitStopLeft = 0f;
            delayLeft = startDelaySeconds;
            AdvanceViews();
        }

        private void HitStop(float seconds)
        {
            hitStopLeft = Mathf.Max(hitStopLeft, seconds);
        }

        private static int PlacedCount(BattleResult fightResult)
        {
            int count = 0;
            foreach (UnitFinalState unit in fightResult.Units)
            {
                count += unit.IsSummoned ? 0 : 1;
            }

            return count;
        }

        private void SpawnUnits(IReadOnlyList<UnitStart> starts)
        {
            for (int i = 0; i < result.Units.Count; i++)
            {
                UnitFinalState unit = result.Units[i];
                UnitStart start = unit.IsSummoned ? SummonedStart(starts[unit.SummonerId], i) : starts[i];
                UnitView view = Instantiate(unitPrefab, BoardLayout.CellToWorld(start.Cell), Quaternion.identity, unitsRoot);
                view.name = unit.Definition.Name + " " + i;

                Color color = unit.Team == Team.TeamA ? teamAColor : teamBColor;
                int maxMana = unit.Definition.Ability != null ? unit.Definition.MaxMana : 0;
                view.Initialize(start.Sprite, color, unit.Rank, unit.MaxHp, maxMana, start.Character, start.FacesLeft, start.PortraitSprite);
                view.FollowPlaybackClock();
                if (unit.IsSummoned)
                {
                    view.HideUntilGrown();
                }

                views.Add(view);
                startCells.Add(start.Cell);
                looks.Add(start.Effects);
            }
        }

        /// <summary>
        /// The start of a unit grown during the fight, on the cell the Summoned event names: the look of its summoner's summoned unit,
        /// or the thornbush's for a fallen Druid's thornbush.
        /// </summary>
        private UnitStart SummonedStart(UnitStart summoner, int unitId)
        {
            UnitAsset asset = summoner.Summons;
            Cell cell = default;
            foreach (BattleEvent battleEvent in result.Events)
            {
                if (battleEvent.Type == BattleEventType.Summoned && battleEvent.UnitId == unitId)
                {
                    cell = battleEvent.To;
                    asset = battleEvent.IsThornbush ? thornbush : asset;
                    break;
                }
            }

            return new UnitStart(asset != null ? asset.BodySprite : null, cell, asset != null ? asset.Effects : default, null, asset != null ? asset.Character : default, summoner.FacesLeft, asset != null ? asset.PortraitSprite : null);
        }

        private void AdvanceViews()
        {
            foreach (UnitView view in views)
            {
                view.Advance(clock);
            }

            projectiles.Advance(clock);
            effects.Advance(clock);
        }
    }
}
