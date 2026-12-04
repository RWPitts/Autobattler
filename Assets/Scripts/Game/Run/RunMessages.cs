using Autobattler.Run;

namespace Autobattler
{
    /// <summary>The short message for a refused run action (a unit that cannot be taken, an event choice that is unavailable).</summary>
    public static class RunMessages
    {
        public static string For(RunResult result)
        {
            switch (result)
            {
                case RunResult.NotEnoughGold:
                    return GameText.Get("prep.error.not_enough_gold");
                case RunResult.BenchFull:
                    return GameText.Get("prep.error.bench_full");
                case RunResult.NotEnoughHearts:
                    return GameText.Get("prep.error.not_enough_hearts");
                case RunResult.SameGear:
                    return GameText.Get("blacksmith.error.same_piece");
                case RunResult.CannotCombine:
                    return GameText.Get("blacksmith.error.cannot_combine");
                default:
                    return GameText.Get("prep.error.invalid");
            }
        }
    }
}
