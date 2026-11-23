using Autobattler.Run;
using Autobattler.Simulation;

namespace Autobattler
{
    /// <summary>
    /// The practice loop: round after round against a fixed list of enemy teams, with a flat gold payment and no hearts, wounds or deaths,
    /// no map and no end. What the Battle scene plays when it is opened without a run, which keeps it useful for testing.
    /// </summary>
    internal sealed class PracticeBattleMode : IBattleMode
    {
        private readonly PracticeEnemies enemies;
        private readonly int runSeed;
        private readonly int goldPerRound;
        private int round = 1;
        private FightOutcome lastOutcome = FightOutcome.Draw;

        public PracticeBattleMode(UnitCatalogAsset catalog, PracticeEnemies enemies, int runSeed, int startingGold, int goldPerRound)
        {
            Catalog = catalog;
            this.enemies = enemies;
            this.runSeed = runSeed;
            this.goldPerRound = goldPerRound;
            State = new PrepState(catalog.BuildCatalog(), runSeed, startingGold);
        }

        public PrepState State { get; }
        public UnitCatalogAsset Catalog { get; }
        public EnemyTeam Enemy => enemies.TeamForRound(round);
        public string ProgressText => GameText.Format("round.label", round);
        public EnemyThreat? Threat => null;
        public int? Hearts => null;
        public RunState Run => null;
        public int FightSeed => unchecked(runSeed * 31 + round);

        public TeamSetup BuildEnemyTeam()
        {
            return Enemy.ToTeamSetup();
        }

        public RunFightSummary? FightEnded(BattleResult result)
        {
            lastOutcome = FightOutcomes.Of(result);
            return null;
        }

        public BattleNext Continue()
        {
            State.AddGold(goldPerRound);
            State.CompleteFight(lastOutcome);
            round++;
            return BattleNext.Prep;
        }
    }
}
