using System.Collections.Generic;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Runs the battle screen: spawns the units from a <see cref="BattleSetup"/>, simulates the whole fight at once,
    /// then plays its events back on a clock that the speed buttons scale.
    /// </summary>
    public sealed class BattlePlayback : MonoBehaviour
    {
        [Header("Fight")]
        [SerializeField, Tooltip("The matchup to fight: both teams' units, star levels and cells, and the seed.")]
        private BattleSetup setup;

        [SerializeField, Min(0f), Tooltip("Real seconds to show the starting board before the fight begins.")]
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

        [Header("Look")]
        [SerializeField, Tooltip("Body colour of team A, the player's side.")]
        private Color teamAColor = new Color(0.3f, 0.55f, 1f, 1f);

        [SerializeField, Tooltip("Body colour of team B, the enemy side.")]
        private Color teamBColor = new Color(1f, 0.35f, 0.35f, 1f);

        private readonly List<UnitView> views = new List<UnitView>();
        private PlaybackDirector director;
        private float delayLeft;
        private float clock;

        /// <summary>How many fight seconds pass per real second: 1, 2 or 4.</summary>
        public float Speed { get; private set; } = 1f;

        public void SetSpeed(float speed)
        {
            Speed = speed;
        }

        private void Start()
        {
            if (setup == null)
            {
                Debug.LogError("BattlePlayback has no Battle Setup assigned.", this);
                enabled = false;
                return;
            }

            BattleResult result = setup.Simulate();
            SpawnUnits(result);
            director = new PlaybackDirector(result, views, projectiles, projectileSeconds);
            delayLeft = startDelaySeconds;
            AdvanceViews();
        }

        private void Update()
        {
            if (delayLeft > 0f)
            {
                delayLeft -= Time.deltaTime;
                return;
            }

            clock += Time.deltaTime * Speed;
            director.Advance(clock);
            AdvanceViews();
        }

        private void SpawnUnits(BattleResult result)
        {
            IReadOnlyList<PlacementEntry> placements = setup.GetPlacementsInIdOrder();
            for (int i = 0; i < placements.Count; i++)
            {
                PlacementEntry placement = placements[i];
                UnitFinalState unit = result.Units[i];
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
