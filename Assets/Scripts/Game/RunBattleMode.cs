using System.Collections.Generic;
using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Autobattler
{
    /// <summary>
    /// A run's fight, elite or boss stop: the prep is the run's own <see cref="PrepState"/> and the enemy is the stop's
    /// group. The fight's result goes to <see cref="RunState.ResolveFight"/> the moment the fight ends; Continue then
    /// goes to the Fallen step (the hearts could not pay for every unit that fell), stays here (a loss: the stop is fought
    /// again) or goes to the map, which shows whatever comes next.
    /// </summary>
    internal sealed class RunBattleMode : IBattleMode
    {
        private readonly RunState run;
        private readonly RunContentAsset content;
        private EnemyTeam enemy;
        private EnemyThreat threat;

        public RunBattleMode(RunState run, RunContentAsset content)
        {
            this.run = run;
            this.content = content;
            enemy = EnemyOfCurrentGroup();
            threat = run.CurrentGroup.Threat;
        }

        public PrepState State => run.Prep;
        public UnitCatalogAsset Catalog => content.Units;
        public string ProgressText => GameText.Format("prep.act_progress", run.Prep.Act, run.CurrentStop.Type == StopType.Boss
            ? GameText.Get("prep.boss_fight")
            : StopsToBoss.Text(run.CurrentStop.Id.Floor));
        public int? Hearts => run.Hearts;
        public RunState Run => run;
        public int FightSeed => run.FightSeed;

        public EnemyTeam Enemy
        {
            get
            {
                // The group is only known while preparing; after the result the last one stays.
                if (run.Phase == RunPhase.Prep)
                {
                    enemy = EnemyOfCurrentGroup();
                    threat = run.CurrentGroup.Threat;
                }

                return enemy;
            }
        }

        public EnemyThreat? Threat
        {
            get
            {
                _ = Enemy;
                return threat;
            }
        }

        public TeamSetup BuildEnemyTeam()
        {
            return run.CurrentGroup.BuildTeam(Catalog.DefinitionOf, run.CurrentStop.Id.Floor);
        }

        /// <summary>The current stop's group as it is on the stop's floor: every unit at the rank it has there.</summary>
        private EnemyTeam EnemyOfCurrentGroup()
        {
            return content.Groups.Get(run.CurrentGroup.Id).TeamOnFloor(run.CurrentStop.Id.Floor);
        }

        public RunFightSummary? FightEnded(BattleResult result)
        {
            int goldBefore = run.Prep.Gold;
            int heartsBefore = run.Hearts;
            FightOutcome outcome = FightOutcomes.Of(result);
            List<Slot> fallen = FightFallen.SlotsOf(run.Prep.Roster, result);
            int stolen = FightPickpocket.GoldOf(result);
            run.ResolveFight(outcome, fallen, stolen);
            int heartsPaid = Mathf.Max(0, heartsBefore - run.Hearts);
            return new RunFightSummary(outcome == FightOutcome.Win, run.Prep.Gold - goldBefore, run.Hearts, heartsPaid, fallen.Count, RunRules.PickpocketPay(stolen, outcome));
        }

        public BattleNext Continue()
        {
            if (run.Phase == RunPhase.Fallen)
            {
                return BattleNext.Fallen;
            }

            if (run.Phase == RunPhase.Prep)
            {
                return BattleNext.Prep;
            }

            SceneManager.LoadScene(SceneNames.MAP);
            return BattleNext.Map;
        }
    }
}
