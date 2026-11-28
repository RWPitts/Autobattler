using System;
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
        private readonly RunState run;
        private readonly Toast toast;
        private PrepFeedback feedback;

        /// <param name="run">The run being played, whose hearts pay for a heal; null in the practice loop, where nobody is Wounded.</param>
        public PrepCommands(PrepState state, RunState run, Toast toast)
        {
            this.state = state;
            this.run = run;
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

        /// <summary>Gives the unit in <paramref name="slot"/> the promotion branch the player picked; the screen answers the state's event.</summary>
        public PrepResult Promote(Slot slot, PromotionBranch branch)
        {
            return Report(state.PromoteUnit(slot, branch));
        }

        /// <summary>Heals the Wounded unit in a slot for a heart. A refusal shows its reason in a toast.</summary>
        public RunResult Heal(Slot slot)
        {
            if (run == null)
            {
                return RunResult.WrongPhase;
            }

            RunResult result = run.HealUnit(slot);
            if (result == RunResult.Ok)
            {
                feedback?.Healed(slot);
            }
            else if (result == RunResult.NotEnoughHearts)
            {
                toast.Show(RunMessages.For(result));
                feedback?.HealRefused();
            }

            return result;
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

        /// <summary>Claims the unit a Recruit die shows, for free; the claim effect plays from the state's event.</summary>
        public PrepResult Claim(int die)
        {
            return DiceAction(() => state.ClaimFace(die));
        }

        /// <summary>Spends a roll to throw the dice again for free.</summary>
        public PrepResult Pass()
        {
            return DiceAction(state.PassRoll);
        }

        /// <summary>Spends a roll and gold to throw the dice again.</summary>
        public PrepResult Rethrow()
        {
            PrepResult result = DiceAction(state.Rethrow);
            if (result == PrepResult.Ok)
            {
                feedback?.Dice.Rethrown();
            }

            return result;
        }

        private PrepResult DiceAction(Func<PrepResult> action)
        {
            feedback?.Dice.ActionStarting();
            PrepResult result = Report(action());
            if (result != PrepResult.Ok)
            {
                feedback?.Dice.ActionRefused();
            }

            return result;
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
