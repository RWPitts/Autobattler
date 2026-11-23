using Autobattler.Run;

namespace Autobattler
{
    /// <summary>
    /// The prep actions the screen's controls call. Each runs on the <see cref="PrepState"/>, shows the reason in a
    /// toast when it is refused, and tells the <see cref="PrepFeedback"/> what happened so the screen can answer it.
    /// </summary>
    public sealed class PrepCommands
    {
        private readonly PrepState state;
        private readonly Toast toast;
        private PrepFeedback feedback;

        public PrepCommands(PrepState state, Toast toast)
        {
            this.state = state;
            this.toast = toast;
        }

        /// <summary>Connects the feedback, which is built after the controls that call these commands.</summary>
        public void AttachFeedback(PrepFeedback prepFeedback)
        {
            feedback = prepFeedback;
        }

        public PrepResult Buy(int cardIndex)
        {
            PrepResult result = Report(state.BuyCard(cardIndex));
            if (result == PrepResult.Ok)
            {
                feedback?.CardBought();
            }

            return result;
        }

        public PrepResult Sell(Slot slot)
        {
            OwnedUnit unit = state.Roster.Get(slot);
            PrepResult result = Report(state.SellUnit(slot));
            if (result == PrepResult.Ok)
            {
                feedback?.Sold(slot, unit);
            }

            return result;
        }

        public PrepResult Move(Slot from, Slot to)
        {
            PrepResult result = Report(state.MoveUnit(from, to));
            if (result == PrepResult.Ok)
            {
                feedback?.Moved(from, to);
            }

            return result;
        }

        /// <summary>Trains the unit in <paramref name="target"/> with the copy in <paramref name="copy"/>; the training effect plays from the state's event.</summary>
        public PrepResult Train(Slot copy, Slot target)
        {
            return Report(state.TrainUnit(copy, target));
        }

        public PrepResult Reroll()
        {
            feedback?.RerollStarting();
            PrepResult result = Report(state.Reroll());
            if (result != PrepResult.Ok)
            {
                feedback?.RerollRefused();
            }

            return result;
        }

        public PrepResult BuyXp()
        {
            PrepResult result = Report(state.BuyXp());
            if (result == PrepResult.Ok)
            {
                feedback?.XpBought();
            }

            return result;
        }

        public void ToggleFreeze()
        {
            state.ToggleFreeze();
            feedback?.FreezeToggled();
        }

        private PrepResult Report(PrepResult result)
        {
            string key = PrepMessages.KeyFor(result);
            if (key != null)
            {
                toast.Show(GameText.Get(key));
                feedback?.Failed(result);
            }

            return result;
        }
    }
}
