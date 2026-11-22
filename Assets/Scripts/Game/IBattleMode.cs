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

        /// <summary>What the top bar says about progress: "Round 3" or "Floor 5".</summary>
        string ProgressText { get; }

        /// <summary>The lives the player has left, or null when the mode has no lives (the practice loop).</summary>
        int? Lives { get; }

        int FightSeed { get; }

        /// <summary>The enemy team as the simulation takes it.</summary>
        TeamSetup BuildEnemyTeam();

        /// <summary>The fight has been played to its end: records its result. Returns what the result screen shows of a run (null for none).</summary>
        RunFightSummary? FightEnded(BattleResult result);

        /// <summary>The player pressed Continue on the result. True when prep goes on in this scene; false when the mode left it.</summary>
        bool Continue();
    }
}
