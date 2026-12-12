using System;
using System.Collections.Generic;
using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// The flow of the battle screen: prep, then the fight, then its result, then prep again or off to the map. It plays
    /// a run's fight when a run is active at a fight stop, and the practice loop when the scene is opened by itself. The
    /// screens read the prep state, the enemy and the phase from here and never ask which of the two it is; the two
    /// differ only in the <see cref="IBattleMode"/> behind it.
    /// </summary>
    public sealed class BattleFlow : MonoBehaviour
    {
        [Header("Practice loop (when no run is active)")]
        [SerializeField, Tooltip("Seed of the practice run: the shop rolls and the fights. 0 picks a new random seed each time the scene plays.")]
        private int runSeed;

        [SerializeField, Min(0), Tooltip("Gold the practice loop starts with.")]
        private int startingGold = 10;

        [SerializeField, Min(0), Tooltip("Gold the practice loop adds when a fight is over and the next round starts.")]
        private int goldPerRound = 5;

        [SerializeField, Tooltip("The units the practice loop's shop sells. A run uses the units of its own content instead.")]
        private UnitCatalogAsset catalog;

        [SerializeField, Tooltip("The enemy team of each practice round.")]
        private PracticeEnemies enemies;

        [SerializeField, Tooltip("Play-checks: when set, the Battle scene opened without a run plays this fight at once, and Replay replays it. Leave empty for the practice loop.")]
        private BattleSetup showcase;

        [Header("Scene references")]
        [SerializeField, Tooltip("Plays the fights.")]
        private BattlePlayback playback;

        [SerializeField, Tooltip("The result screen whose Continue button leaves the result.")]
        private ResultScreen results;

        private IBattleMode mode;

        /// <summary>Raised whenever <see cref="Phase"/> changes.</summary>
        public event Action OnPhaseChanged;

        public PrepState State => mode.State;
        public UnitCatalogAsset Catalog => mode.Catalog;
        public BattlePhase Phase { get; private set; } = BattlePhase.Prep;

        /// <summary>True while a run is being played (the top bar then shows hearts); false for the practice loop.</summary>
        public bool IsRun => mode.Hearts.HasValue;

        /// <summary>The hearts releasing this unit gives back: its worth in a run, none in the practice loop.</summary>
        public int ReleaseRefund(OwnedUnit unit)
        {
            return IsRun ? State.Bonuses.HeartCost(unit.Rank) : 0;
        }

        /// <summary>The hearts of the run (only while <see cref="IsRun"/>).</summary>
        public int Hearts => mode.Hearts.GetValueOrDefault();

        /// <summary>The run being played, or null in the practice loop. The Fallen step goes through it.</summary>
        public RunState Run => mode.Run;

        /// <summary>"Round 3" or "Floor 5": where the top bar says the player is.</summary>
        public string ProgressText => mode.ProgressText;

        public EnemyTeam Enemy => mode.Enemy;

        /// <summary>What the enemy team is built to do, or null in the practice loop.</summary>
        public EnemyThreat? Threat => mode.Threat;
        public Color PlayerColor => playback.TeamAColor;
        public Color EnemyColor => playback.TeamBColor;

        /// <summary>Whether FIGHT can be pressed: it is prep time and at least one unit stands on the board.</summary>
        public bool CanFight => Phase == BattlePhase.Prep && State.Roster.BoardCount > 0;

        /// <summary>A unit of the board ranked up from the fight that just ended: the unit standing for it on the fight screen shows its new rank and what it gained.</summary>
        public void ShowRankUp(Cell boardCell, LevelUpSummary levelUp)
        {
            playback.RankUp(boardCell, levelUp);
            results.WaitForLevelUps();
        }

        /// <summary>Simulates this fight and starts playing it. Does nothing unless <see cref="CanFight"/>.</summary>
        public void StartFight()
        {
            if (!CanFight)
            {
                return;
            }

            TeamSetup teamA = State.BuildTeam(Catalog.DefinitionOf);
            BattleResult result = BattleEngine.Simulate(mode.FightSeed, teamA, mode.BuildEnemyTeam());
            playback.Play(result, UnitStartsOf(teamA, Enemy), Catalog.Capstones);
            SetPhase(BattlePhase.Fight);
        }

        /// <summary>Plays the <see cref="showcase"/> fight: both teams come from the setup, so no prep or shop is involved.</summary>
        private void StartShowcase()
        {
            var starts = new List<UnitStart>();
            foreach (PlacementEntry placement in showcase.GetPlacementsInIdOrder())
            {
                bool isTeamB = placement.Cell.Row >= SimulationRules.ROWS / 2;
                UnitAsset unit = placement.Unit;
                starts.Add(new UnitStart(unit.BodySprite, placement.Cell, unit.Effects, unit.SummonedUnit, unit.Character, isTeamB, unit.PortraitSprite));
            }

            playback.Play(showcase.Simulate(), starts, showcase.Capstones);
            SetPhase(BattlePhase.Fight);
        }

        private void Start()
        {
            if (showcase != null && !IsRun)
            {
                StartShowcase();
            }
        }

        private void Awake()
        {
            RunSession session = RunSession.Current;
            RunState run = session?.Active;
            if (run != null && (run.Phase == RunPhase.Prep || run.Phase == RunPhase.Fallen))
            {
                mode = new RunBattleMode(run, session.ContentAsset);

                // A run saved on the Fallen step resumes there, with no fight or result to show first.
                Phase = run.Phase == RunPhase.Fallen ? BattlePhase.Fallen : BattlePhase.Prep;
                return;
            }

            int seed = runSeed != 0 ? runSeed : UnityEngine.Random.Range(1, int.MaxValue);
            Debug.Log("Practice loop run seed: " + seed);
            mode = new PracticeBattleMode(catalog, enemies, seed, startingGold, goldPerRound);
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
            if (Phase != BattlePhase.Fight)
            {
                return;
            }

            results.SetRunSummary(mode.FightEnded(result));
            SetPhase(BattlePhase.Result);
        }

        private void Continue()
        {
            playback.Stop();
            Advance();
        }

        /// <summary>The player confirmed the Fallen step: on to the boss's prep, or to the map (or the end of the run).</summary>
        public void ConfirmFallen()
        {
            if (Phase == BattlePhase.Fallen && Run.ConfirmFallen() == RunResult.Ok)
            {
                Advance();
            }
        }

        private void Advance()
        {
            switch (mode.Continue())
            {
                case BattleNext.Prep:
                    SetPhase(BattlePhase.Prep);
                    break;
                case BattleNext.Fallen:
                    SetPhase(BattlePhase.Fallen);
                    break;
            }
        }

        private void SetPhase(BattlePhase phase)
        {
            Phase = phase;
            OnPhaseChanged?.Invoke();
        }

        /// <summary>The sprites and start cells of a fight's placed units in unit-id order: team A (from the catalog), then the enemy team. Units grown during the fight take their look from their summoner's start.</summary>
        private List<UnitStart> UnitStartsOf(TeamSetup teamA, EnemyTeam enemy)
        {
            var starts = new List<UnitStart>();
            foreach (UnitPlacement placement in teamA.Placements)
            {
                UnitAsset unit = Catalog.Get(placement.Definition.Name);
                PickOption branch = State.Roster.Get(Slot.Board(placement.Cell))?.Branch ?? PickOption.None;
                starts.Add(new UnitStart(unit.BodySprite, placement.Cell, unit.Effects, unit.SummonedUnit, unit.CharacterFor(branch), false, unit.PortraitSprite));
            }

            foreach (PlacementEntry placement in enemy.Placements)
            {
                starts.Add(new UnitStart(placement.Unit.BodySprite, placement.Cell, placement.Unit.Effects, placement.Unit.SummonedUnit, placement.Unit.Character, true, placement.Unit.PortraitSprite));
            }

            return starts;
        }
    }
}
