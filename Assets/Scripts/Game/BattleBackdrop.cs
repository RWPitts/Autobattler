using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Puts the scenery of the current stop behind the board when the battle scene starts: the run content's fight
    /// backdrop for a normal fight, its big-fight backdrop for an elite, or the dedicated boss backdrop. The practice loop, or content
    /// without a backdrop, keeps the camera's plain colour.
    /// </summary>
    public sealed class BattleBackdrop : MonoBehaviour
    {
        [SerializeField, Tooltip("The battle flow, which knows whether a run's stop is being fought.")]
        private BattleFlow flow;

        /// <summary>Chooses scenery by encounter type, with the elite arena as the boss's fallback.</summary>
        public static T Pick<T>(StopType? stop, T fightBackdrop, T bigFightBackdrop, T bossBackdrop = null) where T : class
        {
            switch (stop)
            {
                case StopType.Fight:
                    return fightBackdrop;
                case StopType.Elite:
                    return bigFightBackdrop;
                case StopType.Boss:
                    return bossBackdrop ?? bigFightBackdrop;
                default:
                    return null;
            }
        }

        private void Start()
        {
            RunState run = flow.Run;
            RunContentAsset content = RunSession.Current?.ContentAsset;
            if (run == null || content == null)
            {
                return;
            }

            GameObject backdrop = Pick(run.CurrentStop?.Type, content.FightBackdrop, content.BigFightBackdrop, content.BossBackdrop);
            if (backdrop != null)
            {
                Instantiate(backdrop, transform);
            }
        }
    }
}
