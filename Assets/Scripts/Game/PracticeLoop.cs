using System;
using System.Collections.Generic;
using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// The practice loop of the battle screen: prep, then fight the round's enemy team, then the result, then prep again
    /// with more gold and a stronger enemy. It owns the run's <see cref="PrepState"/> and the phase; the screens only
    /// read them. A placeholder until the real run (lives, map, economy) is built.
    /// </summary>
    public sealed class PracticeLoop : MonoBehaviour
    {
        [Header("Run")]
        [SerializeField, Tooltip("Seed of the run: the shop rolls and the fights. 0 picks a new random seed each time the scene plays.")]
        private int runSeed;

        [SerializeField, Min(0), Tooltip("Gold the run starts with. A placeholder until the real economy arrives (Phase 4).")]
        private int startingGold = 10;

        [SerializeField, Min(0), Tooltip("Gold added when a fight is over and the next round starts. A placeholder until the real economy arrives (Phase 4).")]
        private int goldPerRound = 5;

        [Header("Content")]
        [SerializeField, Tooltip("The units the shop sells, and where their sprites and stats come from.")]
        private UnitCatalogAsset catalog;

        [SerializeField, Tooltip("The enemy team of each round.")]
        private PracticeEnemies enemies;

        [Header("Scene references")]
        [SerializeField, Tooltip("Plays the fights.")]
        private BattlePlayback playback;

        [SerializeField, Tooltip("The result screen whose Continue button starts the next round.")]
        private ResultScreen results;

        private PrepState state;

        /// <summary>Raised whenever <see cref="Phase"/> changes.</summary>
        public event Action OnPhaseChanged;

        public PrepState State => state;
        public UnitCatalogAsset Catalog => catalog;
        public PracticePhase Phase { get; private set; } = PracticePhase.Prep;

        /// <summary>The round being prepared or fought; the first round is 1.</summary>
        public int Round { get; private set; } = 1;

        /// <summary>The seed this run really uses: the Inspector's seed, or the random one picked when the scene started.</summary>
        public int RunSeed { get; private set; }

        public EnemyTeam Enemy => enemies.TeamForRound(Round);
        public Color PlayerColor => playback.TeamAColor;
        public Color EnemyColor => playback.TeamBColor;

        /// <summary>Whether FIGHT can be pressed: it is prep time and at least one unit stands on the board.</summary>
        public bool CanFight => Phase == PracticePhase.Prep && state.Roster.BoardCount > 0;

        /// <summary>Simulates the fight of this round and starts playing it. Does nothing unless <see cref="CanFight"/>.</summary>
        public void StartFight()
        {
            if (!CanFight)
            {
                return;
            }

            TeamSetup teamA = state.BuildTeam(catalog.DefinitionOf);
            TeamSetup teamB = Enemy.ToTeamSetup();
            BattleResult result = BattleEngine.Simulate(unchecked(RunSeed * 31 + Round), teamA, teamB, ClassCounters.BuildTable());
            playback.Play(result, UnitStartsOf(teamA, Enemy));
            SetPhase(PracticePhase.Fight);
        }

        private void Awake()
        {
            RunSeed = runSeed != 0 ? runSeed : UnityEngine.Random.Range(1, int.MaxValue);
            Debug.Log("Practice loop run seed: " + RunSeed);
            state = new PrepState(catalog.BuildCatalog(), RunSeed, startingGold);
        }

        private void OnEnable()
        {
            playback.OnFightEnded += HandleFightEnded;
            results.OnContinueClicked += Continue;
        }

        private void OnDisable()
        {
            playback.OnFightEnded -= HandleFightEnded;
            results.OnContinueClicked -= Continue;
        }

        private void HandleFightEnded(BattleResult result)
        {
            if (Phase == PracticePhase.Fight)
            {
                SetPhase(PracticePhase.Result);
            }
        }

        private void Continue()
        {
            playback.Stop();
            state.AddGold(goldPerRound);
            state.CompleteFight();
            Round++;
            SetPhase(PracticePhase.Prep);
        }

        private void SetPhase(PracticePhase phase)
        {
            Phase = phase;
            OnPhaseChanged?.Invoke();
        }

        /// <summary>The sprites and start cells of a fight's units in unit-id order: team A (from the catalog), then the enemy team.</summary>
        private List<UnitStart> UnitStartsOf(TeamSetup teamA, EnemyTeam enemy)
        {
            var starts = new List<UnitStart>();
            foreach (UnitPlacement placement in teamA.Placements)
            {
                starts.Add(new UnitStart(catalog.Get(placement.Definition.Name).BodySprite, placement.Cell));
            }

            foreach (PlacementEntry placement in enemy.Placements)
            {
                starts.Add(new UnitStart(placement.Unit.BodySprite, placement.Cell));
            }

            return starts;
        }
    }
}
