using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>The Banner-Bearer's free carve: one face on each die (a new pick on a die replaces that die's pick), into one of the run's classes.</summary>
    public sealed class BannerCarveRule : ICarveRule
    {
        private readonly VisualElement leaderSlot;

        /// <param name="leaderSlot">The leader's portrait in the top bar, which swells when the carve is done.</param>
        public BannerCarveRule(VisualElement leaderSlot)
        {
            this.leaderSlot = leaderSlot;
        }

        public int FaceCount => RunRules.BANNER_CARVE_FACES;

        public string FacesLabel => GameText.Get("leader.banner_pick_faces");

        public bool CanTake(RunState run, UnitClass unitClass)
        {
            return run.CanBannerCarve(unitClass);
        }

        /// <summary>Keeps at most one face per die, in die order (the n-th pick is on die n once all are picked).</summary>
        public void Toggle(List<int> picks, int face)
        {
            if (picks.Remove(face))
            {
                return;
            }

            int die = face / RunRules.DIE_FACES;
            picks.RemoveAll(picked => picked / RunRules.DIE_FACES == die);
            picks.Add(face);
            picks.Sort();
        }

        public bool CanCarve(RunState run, UnitClass unitClass, IReadOnlyList<int> faces)
        {
            return run.CanBannerCarve(unitClass) && run.Prep.Dice.CanCarveOnEachDie(unitClass, faces);
        }

        public RunResult Carve(RunState run, UnitClass unitClass, IReadOnlyList<int> faces)
        {
            return run.BannerCarve(unitClass, faces);
        }

        public void Celebrate(StopFeedback feedback, IReadOnlyList<VisualElement> carved, UnitClass unitClass)
        {
            feedback.BannerCarved(carved, unitClass, leaderSlot);
        }
    }
}
