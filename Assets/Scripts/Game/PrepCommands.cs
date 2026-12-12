using System;
using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// The party actions the controls call, on the prep screen and on the map. Each runs on the <see cref="PrepState"/>,
    /// shows the reason in a toast when it is refused, and tells the feedback what happened so the screen can answer it:
    /// the party actions (release, gear on and off, a refusal) go to an <see cref="IPartyFeedback"/>, the prep-only ones
    /// to the <see cref="PrepFeedback"/>. On the map every party change that went through is also handed to a callback,
    /// which saves it.
    /// </summary>
    public sealed class PrepCommands
    {
        private readonly Func<PrepState> stateSource;
        private readonly Toast toast;
        private readonly Action onPartyChanged;
        private PrepFeedback feedback;
        private IPartyFeedback partyFeedback;

        public PrepCommands(PrepState state, Toast toast)
            : this(() => state, toast)
        {
        }

        /// <param name="state">The party, read on each action (the map's run can be replaced by a new one).</param>
        /// <param name="onPartyChanged">Called after a release, a training or a gear change went through (the map saves the run); null on prep.</param>
        public PrepCommands(Func<PrepState> state, Toast toast, Action onPartyChanged = null)
        {
            stateSource = state;
            this.toast = toast;
            this.onPartyChanged = onPartyChanged;
        }

        private PrepState State => stateSource();

        /// <summary>Connects the prep screen's feedback, which is built after the controls that call these commands.</summary>
        public void AttachFeedback(PrepFeedback prepFeedback)
        {
            feedback = prepFeedback;
            partyFeedback = prepFeedback;
        }

        /// <summary>Connects the feedback of the party actions where there is no prep screen (the map).</summary>
        public void AttachPartyFeedback(IPartyFeedback feedbackOfParty)
        {
            partyFeedback = feedbackOfParty;
        }

        public PrepResult Release(Slot slot)
        {
            OwnedUnit unit = State.Roster.Get(slot);
            PrepResult result = Report(State.ReleaseUnit(slot));
            if (result == PrepResult.Ok)
            {
                partyFeedback?.Released(slot, unit);
                onPartyChanged?.Invoke();
            }

            return result;
        }

        public PrepResult Move(Slot from, Slot to)
        {
            PrepResult result = Report(State.MoveUnit(from, to));
            if (result == PrepResult.Ok)
            {
                feedback?.Moved(from, to);
            }

            return result;
        }

        /// <summary>Trains the unit in <paramref name="target"/> with the copy in <paramref name="copy"/>; the training effect plays from the state's event.</summary>
        public PrepResult Train(Slot copy, Slot target)
        {
            return PartyChange(State.TrainUnit(copy, target));
        }

        /// <summary>Makes the next promotion pick of the unit in <paramref name="slot"/> with the option the player chose; the screen answers the state's event.</summary>
        public PrepResult Promote(Slot slot, PickOption option)
        {
            return Report(State.PromoteUnit(slot, option));
        }

        /// <summary>Ascension: the unit in <paramref name="slot"/> takes the rule of the class the player chose; the screen answers the state's event.</summary>
        public PrepResult Ascend(Slot slot, UnitClass unitClass)
        {
            return Report(State.AscendUnit(slot, unitClass));
        }

        /// <summary>Retrain: switches the promoted unit in <paramref name="slot"/> to its other branch, free, once per prep.</summary>
        public PrepResult Retrain(Slot slot)
        {
            PrepResult result = Report(State.RetrainUnit(slot));
            if (result == PrepResult.Ok)
            {
                feedback?.Retrained(slot);
            }

            return result;
        }

        /// <summary>Puts the Armory piece at <paramref name="armoryIndex"/> on the unit in <paramref name="unit"/>; <paramref name="dropPoint"/> is where its picture was dropped on the panel.</summary>
        public PrepResult EquipGear(int armoryIndex, Slot unit, Vector2 dropPoint)
        {
            OwnedGear? piece = PieceAt(GearLocation.InArmory(armoryIndex));
            PrepResult result = Report(State.EquipGear(armoryIndex, unit));
            if (result == PrepResult.Ok)
            {
                partyFeedback?.Equipped(dropPoint, unit, piece.Value);
                onPartyChanged?.Invoke();
            }

            return result;
        }

        /// <summary>Takes a worn piece off its unit into the Armory.</summary>
        public PrepResult UnequipGear(Slot unit, int gearIndex, Vector2 dropPoint)
        {
            OwnedGear? piece = PieceAt(GearLocation.Worn(unit, gearIndex));
            PrepResult result = Report(State.UnequipGear(unit, gearIndex));
            if (result == PrepResult.Ok)
            {
                partyFeedback?.Unequipped(dropPoint, piece.Value);
                onPartyChanged?.Invoke();
            }

            return result;
        }

        /// <summary>Moves a worn piece straight onto another unit.</summary>
        public PrepResult MoveGear(Slot from, int gearIndex, Slot to, Vector2 dropPoint)
        {
            OwnedGear? piece = PieceAt(GearLocation.Worn(from, gearIndex));
            PrepResult result = Report(State.MoveGear(from, gearIndex, to));
            if (result == PrepResult.Ok)
            {
                partyFeedback?.Equipped(dropPoint, to, piece.Value);
                onPartyChanged?.Invoke();
            }

            return result;
        }

        /// <summary>Sells a piece from the Armory, or takes a worn piece off and sells it in one go.</summary>
        public PrepResult SellGear(GearLocation location, Vector2 dropPoint)
        {
            OwnedGear? piece = PieceAt(location);
            int goldBefore = State.Gold;
            PrepResult result = Report(location.IsWorn ? State.SellWornGear(location.Unit, location.Index) : State.SellGear(location.Index));
            if (result == PrepResult.Ok)
            {
                feedback?.Gear.Sold(dropPoint, piece.Value, State.Gold - goldBefore);
            }

            return result;
        }

        /// <summary>Buys the gear shop's card at <paramref name="card"/> into the Armory.</summary>
        public PrepResult BuyGear(int card)
        {
            OwnedGear? piece = card >= 0 && card < State.GearShop.Size ? State.GearShop.CardAt(card) : null;
            PrepResult result = Report(State.BuyGear(card));
            if (result == PrepResult.Ok)
            {
                feedback?.GearShop.Bought(card, piece.Value);
            }

            return result;
        }

        public PrepResult RerollGearShop()
        {
            PrepResult result = Report(State.RerollGearShop());
            if (result == PrepResult.Ok)
            {
                feedback?.GearShop.Rerolled();
            }

            return result;
        }

        public PrepResult ToggleGearShopFreeze()
        {
            PrepResult result = Report(State.ToggleGearShopFreeze());
            if (result == PrepResult.Ok)
            {
                feedback?.GearShop.FreezeToggled(State.GearShop.IsFrozen);
            }

            return result;
        }

        /// <summary>Raised after a claim of a die that was part of a pair or a triple, with that combo and whether the die was a Training face.</summary>
        public event Action<DiceCombo, bool> OnComboClaimed;

        /// <summary>Claims the unit a Recruit die shows, for free; the claim effect plays from the state's event.</summary>
        public PrepResult Claim(int die)
        {
            DiceCombo combo = die >= 0 && die < RunRules.DICE_COUNT ? State.Dice.ComboAt(die) : DiceCombo.None;
            PrepResult result = DiceAction(() => State.ClaimFace(die));
            if (result == PrepResult.Ok && combo != DiceCombo.None)
            {
                OnComboClaimed?.Invoke(combo, false);
            }

            return result;
        }

        /// <summary>Claims a Training die by training the unit in <paramref name="target"/> with it; the training and claim effects play from the state's events.</summary>
        public PrepResult ClaimTraining(int die, Slot target)
        {
            DiceCombo combo = die >= 0 && die < RunRules.DICE_COUNT ? State.Dice.ComboAt(die) : DiceCombo.None;
            PrepResult result = DiceAction(() => State.ClaimTraining(die, target));
            if (result == PrepResult.Ok && combo != DiceCombo.None)
            {
                OnComboClaimed?.Invoke(combo, true);
            }

            return result;
        }

        /// <summary>Holds a Recruit die for the next rethrow, or lets go of it. It throws nothing, so only the Hold tag answers it.</summary>
        public PrepResult ToggleLock(int die)
        {
            PrepResult result = Report(State.ToggleLock(die));
            if (result == PrepResult.Ok)
            {
                feedback?.Dice.LockToggled(die);
            }

            return result;
        }

        /// <summary>Spends a roll to throw the dice again for free.</summary>
        public PrepResult Pass()
        {
            return DiceAction(State.PassRoll);
        }

        /// <summary>Spends a roll and gold to throw the dice again.</summary>
        public PrepResult Rethrow()
        {
            PrepResult result = DiceAction(State.Rethrow);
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

        /// <summary>The piece at a location before an action moves it, or null when the location holds none (the action is then refused).</summary>
        private OwnedGear? PieceAt(GearLocation location)
        {
            if (location.IsWorn)
            {
                OwnedUnit unit = State.Roster.Get(location.Unit);
                return unit != null && location.Index >= 0 && location.Index < unit.Gear.Count ? unit.Gear[location.Index] : (OwnedGear?)null;
            }

            return location.Index >= 0 && location.Index < State.Armory.Pieces.Count ? State.Armory.Pieces[location.Index] : (OwnedGear?)null;
        }

        /// <summary>Reports a party action and hands it to the change callback when it went through.</summary>
        private PrepResult PartyChange(PrepResult result)
        {
            Report(result);
            if (result == PrepResult.Ok)
            {
                onPartyChanged?.Invoke();
            }

            return result;
        }

        private PrepResult Report(PrepResult result)
        {
            string key = PrepMessages.KeyFor(result);
            if (key != null)
            {
                toast.Show(GameText.Get(key));
                partyFeedback?.Failed(result);
            }

            return result;
        }
    }
}
