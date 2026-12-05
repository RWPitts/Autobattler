using Autobattler.Run;

namespace Autobattler
{
    /// <summary>What the face placer places and how: a face card's or Gilded Path's face on the run, or the blacksmith's Gild.</summary>
    public interface IFacePlaceRule
    {
        /// <summary>The kind of face being placed.</summary>
        FaceKind Kind { get; }

        /// <summary>The placer's title line: which face is being placed (and, for Gilded Path, how many are left).</summary>
        string Title { get; }

        /// <summary>Whether the placement can be backed out of (Back is shown).</summary>
        bool CanGoBack { get; }

        /// <summary>Whether the face could go on a tray face (0 to 17), and the reason when it could not. Changes nothing.</summary>
        RunResult Check(int face);

        /// <summary>Puts the face on a tray face (0 to 17).</summary>
        RunResult Place(int face);

        /// <summary>Backs out of the placement, to what opened it.</summary>
        void Back();
    }
}
