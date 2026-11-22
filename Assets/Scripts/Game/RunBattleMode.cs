using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine.SceneManagement;

namespace Autobattler
{
    /// <summary>
    /// A run's fight, elite or boss stop: the prep is the run's own <see cref="PrepState"/> and the enemy is the stop's
    /// group. The fight's result goes to <see cref="RunState.ResolveFight"/> the moment the fight ends; Continue then
    /// stays here (a boss that was not beaten) or goes to the map, which shows whatever comes next.
    /// </summary>
    internal sealed class RunBattleMode : IBattleMode
    {
        private readonly RunState run;
        private readonly RunContentAsset content;
        private EnemyTeam enemy;

        public RunBattleMode(RunState run, RunContentAsset content)
        {
            this.run = run;
            this.content = content;
            enemy = content.Groups.Get(run.CurrentGroup.Id).Team;
        }

        public PrepState State => run.Prep;
        public UnitCatalogAsset Catalog => content.Units;
        public string ProgressText => GameText.Format("floor.label", run.CurrentStop.Id.Floor);
        public int? Lives => run.Lives;
        public int FightSeed => run.FightSeed;

        public EnemyTeam Enemy
        {
            get
            {
                // The group is only known while preparing; after the result the last one stays.
                if (run.Phase == RunPhase.Prep)
                {
                    enemy = content.Groups.Get(run.CurrentGroup.Id).Team;
                }

                return enemy;
            }
        }

        public TeamSetup BuildEnemyTeam()
        {
            return run.CurrentGroup.BuildTeam(Catalog.DefinitionOf);
        }

        public RunFightSummary? FightEnded(BattleResult result)
        {
            int goldBefore = run.Prep.Gold;
            int livesBefore = run.Lives;
            run.ResolveFight(FightOutcomes.Of(result));
            return new RunFightSummary(run.Prep.Gold - goldBefore, livesBefore, run.Lives);
        }

        public bool Continue()
        {
            if (run.Phase == RunPhase.Prep)
            {
                return true;
            }

            SceneManager.LoadScene(SceneNames.MAP);
            return false;
        }
    }
}
