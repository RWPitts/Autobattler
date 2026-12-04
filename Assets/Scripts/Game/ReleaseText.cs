namespace Autobattler
{
    /// <summary>The words of the Release button and the release cover of the prep row: "Release", or with the hearts it gives back in a run.</summary>
    public static class ReleaseText
    {
        /// <param name="refund">The hearts the release gives back; 0 for none.</param>
        public static string Of(int refund)
        {
            if (refund <= 0)
            {
                return GameText.Get("inspector.release_button");
            }

            return refund == 1 ? GameText.Get("release.hearts_one") : GameText.Format("release.hearts", refund);
        }
    }
}
