using System;
using Autobattler.Run;
using UnityEngine;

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

        public PrepResult Release(Slot slot)
        {
            OwnedUnit unit = state.Roster.Get(slot);
            PrepResult result = Report(state.ReleaseUnit(slot));
            if (result == PrepResult.Ok)
            {
                feedback?.Released(slot, unit);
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

        public PrepResult BuyXp()
        {
            PrepResult result = Report(state.BuyXp());
            if (result == PrepResult.Ok)
            {
                feedback?.XpBought();
            }

            return result;
        }

        /// <summary>Puts the Armory piece at <paramref name="armoryIndex"/> on the unit in <paramref name="unit"/>; <paramref name="dropPoint"/> is where its picture was dropped on the panel.</summary>
        public PrepResult EquipGear(int armoryIndex, Slot unit, Vector2 dropPoint)
        {
            OwnedGear? piece = PieceAt(GearLocation.InArmory(armoryIndex));
            PrepResult result = Report(state.EquipGear(armoryIndex, unit));
            if (result == PrepResult.Ok)
            {
                feedback?.Gear.Equipped(dropPoint, unit, piece.Value);
            }

            return result;
        }

        /// <summary>Takes a worn piece off its unit into the Armory.</summary>
        public PrepResult UnequipGear(Slot unit, int gearIndex, Vector2 dropPoint)
        {
            OwnedGear? piece = PieceAt(GearLocation.Worn(unit, gearIndex));
            PrepResult result = Report(state.UnequipGear(unit, gearIndex));
            if (result == PrepResult.Ok)
            {
                feedback?.Gear.Unequipped(dropPoint, piece.Value);
            }

            return result;
        }

        /// <summary>Moves a worn piece straight onto another unit.</summary>
        public PrepResult MoveGear(Slot from, int gearIndex, Slot to, Vector2 dropPoint)
        {
            OwnedGear? piece = PieceAt(GearLocation.Worn(from, gearIndex));
            PrepResult result = Report(state.MoveGear(from, gearIndex, to));
            if (result == PrepResult.Ok)
            {
                feedback?.Gear.Equipped(dropPoint, to, piece.Value);
            }

            return result;
        }

        /// <summary>Sells a piece from the Armory, or takes a worn piece off and sells it in one go.</summary>
        public PrepResult SellGear(GearLocation location, Vector2 dropPoint)
        {
            OwnedGear? piece = PieceAt(location);
            int goldBefore = state.Gold;
            PrepResult result = Report(location.IsWorn ? state.SellWornGear(location.Unit, location.Index) : state.SellGear(location.Index));
            if (result == PrepResult.Ok)
            {
                feedback?.Gear.Sold(dropPoint, piece.Value, state.Gold - goldBefore);
            }

            return result;
        }

        /// <summary>Buys the gear shop's card at <paramref name="card"/> into the Armory.</summary>
        public PrepResult BuyGear(int card)
        {
            OwnedGear? piece = card >= 0 && card < state.GearShop.Size ? state.GearShop.CardAt(card) : null;
            PrepResult result = Report(state.BuyGear(card));
            if (result == PrepResult.Ok)
            {
                feedback?.Gear.Bought(card, piece.Value);
            }

            return result;
        }

        public PrepResult RerollGearShop()
        {
            PrepResult result = Report(state.RerollGearShop());
            if (result == PrepResult.Ok)
            {
                feedback?.Gear.Rerolled();
            }

            return result;
        }

        public PrepResult ToggleGearShopFreeze()
        {
            PrepResult result = Report(state.ToggleGearShopFreeze());
            if (result == PrepResult.Ok)
            {
                feedback?.Gear.FreezeToggled(state.GearShop.IsFrozen);
            }

            return result;
        }

        /// <summary>Raised after a claim of a die that was part of a pair or a triple, with that combo.</summary>
        public event Action<DiceCombo> OnComboClaimed;

        /// <summary>Claims the unit a Recruit die shows, for free; the claim effect plays from the state's event.</summary>
        public PrepResult Claim(int die)
        {
            DiceCombo combo = die >= 0 && die < RunRules.DICE_COUNT ? state.Dice.ComboAt(die) : DiceCombo.None;
            PrepResult result = DiceAction(() => state.ClaimFace(die));
            if (result == PrepResult.Ok && combo != DiceCombo.None)
            {
                OnComboClaimed?.Invoke(combo);
            }

            return result;
        }

        /// <summary>Holds a Recruit die for the next rethrow, or lets go of it. It throws nothing, so only the Hold tag answers it.</summary>
        public PrepResult ToggleLock(int die)
        {
            PrepResult result = Report(state.ToggleLock(die));
            if (result == PrepResult.Ok)
            {
                feedback?.Dice.LockToggled(die);
            }

            return result;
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

        /// <summary>The piece at a location before an action moves it, or null when the location holds none (the action is then refused).</summary>
        private OwnedGear? PieceAt(GearLocation location)
        {
            if (location.IsWorn)
            {
                OwnedUnit unit = state.Roster.Get(location.Unit);
                return unit != null && location.Index >= 0 && location.Index < unit.Gear.Count ? unit.Gear[location.Index] : (OwnedGear?)null;
            }

            return location.Index >= 0 && location.Index < state.Armory.Pieces.Count ? state.Armory.Pieces[location.Index] : (OwnedGear?)null;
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
