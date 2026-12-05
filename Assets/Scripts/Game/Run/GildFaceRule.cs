using System;
using Autobattler.Run;

namespace Autobattler
{
    /// <summary>The blacksmith's Gild in the face placer: a plain Class face becomes a Gilded face of its class, for gold. Back returns to the blacksmith.</summary>
    public sealed class GildFaceRule : IFacePlaceRule
    {
        private readonly RunState run;
        private readonly Action back;

        /// <param name="back">Returns to the blacksmith's panel.</param>
        public GildFaceRule(RunState run, Action back)
        {
            this.run = run;
            this.back = back;
        }

        public FaceKind Kind => FaceKind.Gilded;

        public string Title => GameText.Format("face_placer.gild", RunRules.GILD_COST);

        public bool CanGoBack => true;

        /// <summary>Whether any face of the tray can be gilded now (Ok), or why none can: no plain Class face is left, or gold is short.</summary>
        public static RunResult CheckAny(RunState run)
        {
            RunResult reason = RunResult.InvalidChoice;
            for (int face = 0; face < DiceTray.FACE_COUNT; face++)
            {
                RunResult result = run.CheckGild(face);
                if (result == RunResult.Ok)
                {
                    return result;
                }

                if (result != RunResult.InvalidChoice)
                {
                    reason = result;
                }
            }

            return reason;
        }

        public RunResult Check(int face)
        {
            return run.CheckGild(face);
        }

        public RunResult Place(int face)
        {
            return run.Gild(face);
        }

        public void Back()
        {
            back?.Invoke();
        }
    }
}
