using Autobattler.Run;

namespace Autobattler
{
    /// <summary>
    /// Places the run's open face (<see cref="RunState.PlacingFace"/>): a face card from an elite reward or the merchant,
    /// an event's face, or a Gilded Path face. Back puts a face card or event face off; Gilded Path's faces have no Back.
    /// </summary>
    public sealed class RunFacePlaceRule : IFacePlaceRule
    {
        private readonly RunState run;

        public RunFacePlaceRule(RunState run)
        {
            this.run = run;
        }

        public FaceKind Kind => run.PlacingFace ?? FaceKind.Class;

        public string Title => run.GildedPathLeft > 0
            ? GameText.Format("face_placer.gilded_path", run.GildedPathLeft)
            : GameText.Get("face_placer.title." + Kind.ToString().ToLowerInvariant());

        public bool CanGoBack => run.GildedPathLeft == 0;

        public RunResult Check(int face)
        {
            return run.CheckPlaceFace(face);
        }

        public RunResult Place(int face)
        {
            return run.PlaceFace(face);
        }

        public void Back()
        {
            if (CanGoBack)
            {
                run.CancelFacePlacement();
            }
        }
    }
}
