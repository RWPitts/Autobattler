using Autobattler.Run;
using Autobattler.Simulation;

namespace Autobattler
{
    /// <summary>
    /// What the battle screen takes from whatever is playing it: the practice loop or a run. <see cref="BattleFlow"/> keeps
    /// the phases (prep, fight, result) and the fight itself; a mode owns the prep state, the enemy of the fight, its
    /// seed and what happens when a fight is over.
    /// </summary>
    internal interface IBattleMode
    {
        PrepState State { get; }
        UnitCatalogAsset Catalog { get; }

        /// <summary>The enemy team of the fight being prepared (its units and sprites, for the board and the inspector).</summary>
        EnemyTeam Enemy { get; }

        /// <summary>What the enemy team is built to do, or null when it has no threat (the practice loop).</summary>
        EnemyThreat? Threat { get; }

        /// <summary>What the top bar says about progress: "Round 3" or "Floor 5".</summary>
        string ProgressText { get; }

        /// <summary>The hearts the player has left, or null when the mode has no hearts (the practice loop).</summary>
        int? Hearts { get; }

        /// <summary>The run being played, or null in the practice loop.</summary>
        RunState Run { get; }

        int FightSeed { get; }

        /// <summary>The enemy team as the simulation takes it.</summary>
        TeamSetup BuildEnemyTeam();

        /// <summary>The fight has been played to its end: records its result. Returns what the result screen shows of a run (null for none).</summary>
        RunFightSummary? FightEnded(BattleResult result);

        /// <summary>The player pressed Continue on the result, or confirmed the Fallen step: where the screen goes next. <see cref="BattleNext.Map"/> means the mode left this scene.</summary>
        BattleNext Continue();
    }
}
