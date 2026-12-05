using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>A camp's Carve: any <see cref="RunRules.CARVE_FACES"/> faces of the Recruit dice that aren't the class (a third pick drops the oldest).</summary>
    public sealed class CampCarveRule : ICarveRule
    {
        public int FaceCount => RunRules.CARVE_FACES;

        public string FacesLabel => GameText.Format("camp.carve_pick_faces", RunRules.CARVE_FACES);

        public bool CanTake(RunState run, UnitClass unitClass)
        {
            return run.CanCarve(unitClass);
        }

        public void Toggle(List<int> picks, int face)
        {
            if (picks.Remove(face))
            {
                return;
            }

            if (picks.Count == FaceCount)
            {
                picks.RemoveAt(0);
            }

            picks.Add(face);
        }

        public bool CanCarve(RunState run, UnitClass unitClass, IReadOnlyList<int> faces)
        {
            return faces.Count == FaceCount && run.Prep.Dice.CanCarve(unitClass, faces[0], faces[1]);
        }

        public RunResult Carve(RunState run, UnitClass unitClass, IReadOnlyList<int> faces)
        {
            return run.CampCarve(unitClass, faces[0], faces[1]);
        }

        public void Celebrate(StopFeedback feedback, IReadOnlyList<VisualElement> carved, UnitClass unitClass)
        {
            feedback.FacesCarved(carved, unitClass);
        }
    }
}
