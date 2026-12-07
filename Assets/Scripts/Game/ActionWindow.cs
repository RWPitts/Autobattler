using System.Collections.Generic;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// One attack or cast animation a character plays in a fight: it opens at <see cref="Start"/> and its clip's release
    /// or blow comes at <see cref="Hit"/>, the moment of the Attacked or Cast event.
    /// </summary>
    public readonly struct ActionWindow
    {
        public ActionWindow(bool isCast, float start, float hit, int targetId = BattleEvent.NO_UNIT)
        {
            IsCast = isCast;
            Start = start;
            Hit = hit;
            TargetId = targetId;
        }

        /// <summary>True for a cast (the Skill clip), false for an attack (the Attack clip).</summary>
        public bool IsCast { get; }

        public float Start { get; }
        public float Hit { get; }

        /// <summary>The unit the attack or cast is aimed at, which the character turns to face as the window opens; NO_UNIT when none.</summary>
        public int TargetId { get; }

        /// <summary>
        /// Every attack (and cast, when <paramref name="includesCasts"/>) of unit <paramref name="unitId"/>, in time order.
        /// Each opens <paramref name="leadSeconds"/> before its hit, but never before the fight starts or before the
        /// unit's previous hit, so a very fast attacker still shows every release. A second action on the same tick
        /// replaces the first.
        /// </summary>
        public static List<ActionWindow> ListFor(IReadOnlyList<BattleEvent> events, int unitId, float leadSeconds, bool includesCasts)
        {
            var windows = new List<ActionWindow>();
            foreach (BattleEvent battleEvent in events)
            {
                bool isCast = battleEvent.Type == BattleEventType.Cast;
                if (battleEvent.UnitId != unitId || !(battleEvent.Type == BattleEventType.Attacked || (isCast && includesCasts)))
                {
                    continue;
                }

                float hit = BattleTime.TickToSeconds(battleEvent.Tick);
                int last = windows.Count - 1;
                if (last >= 0 && windows[last].Hit >= hit)
                {
                    windows[last] = new ActionWindow(isCast, windows[last].Start, hit, battleEvent.OtherUnitId);
                    continue;
                }

                float previousHit = last >= 0 ? windows[last].Hit : 0f;
                windows.Add(new ActionWindow(isCast, Mathf.Max(ActionClipTime.StartTime(hit, leadSeconds), previousHit), hit, battleEvent.OtherUnitId));
            }

            return windows;
        }
    }
}
