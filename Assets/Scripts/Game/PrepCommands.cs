using Autobattler.Run;

namespace Autobattler
{
    /// <summary>The prep actions the screen's controls call. Each runs on the <see cref="PrepState"/> and shows the reason in a toast when it is refused.</summary>
    public sealed class PrepCommands
    {
        private readonly PrepState state;
        private readonly Toast toast;

        public PrepCommands(PrepState state, Toast toast)
        {
            this.state = state;
            this.toast = toast;
        }

        public PrepResult Buy(int cardIndex)
        {
            return Report(state.BuyCard(cardIndex));
        }

        public PrepResult Sell(Slot slot)
        {
            return Report(state.SellUnit(slot));
        }

        public PrepResult Move(Slot from, Slot to)
        {
            return Report(state.MoveUnit(from, to));
        }

        public PrepResult Reroll()
        {
            return Report(state.Reroll());
        }

        public PrepResult BuyXp()
        {
            return Report(state.BuyXp());
        }

        public void ToggleFreeze()
        {
            state.ToggleFreeze();
        }

        private PrepResult Report(PrepResult result)
        {
            string key = PrepMessages.KeyFor(result);
            if (key != null)
            {
                toast.Show(GameText.Get(key));
            }

            return result;
        }
    }
}
