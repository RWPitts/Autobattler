using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>What a carve asks of the <see cref="CarvePicker"/>: how many faces and which, which classes can take it, the carve itself and its feedback.</summary>
    public interface ICarveRule
    {
        /// <summary>The faces the carve needs.</summary>
        int FaceCount { get; }

        /// <summary>The line over the dice that says which faces to pick.</summary>
        string FacesLabel { get; }

        bool CanTake(RunState run, UnitClass unitClass);

        /// <summary>Picks or drops a face (0 to 17), keeping the picks the carve allows.</summary>
        void Toggle(List<int> picks, int face);

        bool CanCarve(RunState run, UnitClass unitClass, IReadOnlyList<int> faces);

        RunResult Carve(RunState run, UnitClass unitClass, IReadOnlyList<int> faces);

        /// <summary>Plays the feedback of a carve that went through, on the carved faces' tiles.</summary>
        void Celebrate(StopFeedback feedback, IReadOnlyList<VisualElement> carved, UnitClass unitClass);
    }
}
