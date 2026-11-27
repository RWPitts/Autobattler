using System.Collections.Generic;
using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine.SceneManagement;

namespace Autobattler
{
    /// <summary>
    /// A run's fight, elite or boss stop: the prep is the run's own <see cref="PrepState"/> and the enemy is the stop's
    /// group. The fight's result goes to <see cref="RunState.ResolveFight"/> the moment the fight ends; Continue then
    /// goes to the Fallen step (a loss that killed units), stays here (a boss that was not beaten) or goes to the map,
    /// which shows whatever comes next.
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
        public string ProgressText => run.CurrentStop.Type == StopType.Boss
            ? GameText.Get("prep.boss_fight")
            : StopsToBoss.Text(run.CurrentStop.Id.Floor);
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
            FightOutcome outcome = FightOutcomes.Of(result);
            bool isBoss = run.CurrentStop.Type == StopType.Boss;
            List<Slot> fallen = FightFallen.SlotsOf(run.Prep.Roster, result);
            List<int> fallenIds = FallenUnitIds(result);
            int stolen = FightPickpocket.GoldOf(result);
            run.ResolveFight(outcome, fallen, stolen);
            bool isLoss = outcome == FightOutcome.Loss || (isBoss && outcome == FightOutcome.Draw);
            return new RunFightSummary(run.Prep.Gold - goldBefore, run.Hearts, isLoss ? new List<int>() : fallenIds, isLoss ? fallenIds.Count : 0, isBoss && outcome != FightOutcome.Win,
                RunRules.PickpocketPay(stolen, outcome, isBoss));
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

        /// <summary>The unit ids (in the fight) of the player's units that fell. A treant is not one of them.</summary>
        private static List<int> FallenUnitIds(BattleResult result)
        {
            var ids = new List<int>();
            foreach (UnitFinalState unit in result.Units)
            {
                if (unit.Team == Team.TeamA && !unit.IsAlive && !unit.IsSummoned)
                {
                    ids.Add(unit.Id);
                }
            }

            return ids;
        }
    }
}
