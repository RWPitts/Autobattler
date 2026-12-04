using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Puts the scenery of the current stop behind the board when the battle scene starts: the run content's fight
    /// backdrop for a normal fight, its big-fight backdrop for an elite or the boss. The practice loop, or content
    /// without a backdrop, keeps the camera's plain colour.
    /// </summary>
    public sealed class BattleBackdrop : MonoBehaviour
    {
        [SerializeField, Tooltip("The battle flow, which knows whether a run's stop is being fought.")]
        private BattleFlow flow;

        /// <summary>The backdrop for a stop of type <paramref name="stop"/>: big fights (elite, boss) get their own, other fights the normal one, anything else none.</summary>
        public static T Pick<T>(StopType? stop, T fightBackdrop, T bigFightBackdrop) where T : class
        {
            switch (stop)
            {
                case StopType.Fight:
                    return fightBackdrop;
                case StopType.Elite:
                case StopType.Boss:
                    return bigFightBackdrop;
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

            GameObject backdrop = Pick<GameObject>(run.CurrentStop?.Type, content.FightBackdrop, content.BigFightBackdrop);
            if (backdrop != null)
            {
                Instantiate(backdrop, transform);
            }
        }
    }
}
