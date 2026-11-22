using System;
using System.Collections.Generic;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Runs the battle screen: spawns the units from a <see cref="BattleSetup"/>, simulates the whole fight at once,
    /// then plays its events back on a clock that the speed buttons scale. A hit-stop pauses that clock for a moment
    /// of real time. <see cref="Replay"/> plays the same result again from the starting board.
    /// </summary>
    public sealed class BattlePlayback : MonoBehaviour
    {
        [Header("Fight")]
        [SerializeField, Tooltip("The matchup to fight: both teams' units, star levels and cells, and the seed.")]
        private BattleSetup setup;

        [SerializeField, Min(0f), Tooltip("Real seconds to show the starting board before the fight begins, and again before a replay.")]
        private float startDelaySeconds = 1f;

        [SerializeField, Min(0.01f), Tooltip("Seconds a ranged attack's projectile flies, at 1x speed. The hit shows when it lands.")]
        private float projectileSeconds = 0.15f;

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

        private readonly List<UnitView> views = new List<UnitView>();
        private BattleResult result;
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

        public void SetSpeed(float speed)
        {
            Speed = speed;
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

        private void OnEnable()
        {
            effects.OnHitStop += HitStop;
        }

        private void OnDisable()
        {
            effects.OnHitStop -= HitStop;
        }

        private void Start()
        {
            if (setup == null)
            {
                Debug.LogError("BattlePlayback has no Battle Setup assigned.", this);
                enabled = false;
                return;
            }

            result = setup.Simulate();
            SpawnUnits(result);
            BeginPlayback();
        }

        private void Update()
        {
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
            director = new PlaybackDirector(result, views, projectiles, effects, projectileSeconds);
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

        private void SpawnUnits(BattleResult fightResult)
        {
            IReadOnlyList<PlacementEntry> placements = setup.GetPlacementsInIdOrder();
            for (int i = 0; i < placements.Count; i++)
            {
                PlacementEntry placement = placements[i];
                UnitFinalState unit = fightResult.Units[i];
                UnitView view = Instantiate(unitPrefab, BoardLayout.CellToWorld(placement.Cell), Quaternion.identity, unitsRoot);
                view.name = placement.Unit.NameKey + " " + i;

                Color color = unit.Team == Team.TeamA ? teamAColor : teamBColor;
                int maxMana = unit.Definition.Ability != null ? unit.Definition.MaxMana : 0;
                view.Initialize(placement.Unit.BodySprite, color, unit.StarLevel, unit.MaxHp, maxMana);
                views.Add(view);
            }
        }

        private void AdvanceViews()
        {
            foreach (UnitView view in views)
            {
                view.Advance(clock);
            }

            projectiles.Advance(clock);
        }
    }
}
