using System;
using Autobattler.Run;

namespace Autobattler
{
    /// <summary>Which text tells the player why a prep action was refused.</summary>
    public static class PrepMessages
    {
        /// <summary>The Text.csv key of the reason, or null when there is nothing to say (the action worked, or there was nothing to act on).</summary>
        public static string KeyFor(PrepResult result)
        {
            switch (result)
            {
                case PrepResult.Ok:
                case PrepResult.EmptyCard:
                case PrepResult.EmptySlot:
                    return null;
                case PrepResult.NoRollsLeft:
                    return "dice.rolls_used";
                case PrepResult.NotEnoughGold:
                    return "prep.error.not_enough_gold";
                case PrepResult.BenchFull:
                    return "prep.error.bench_full";
                case PrepResult.BoardFull:
                    return "prep.error.board_full";
                case PrepResult.MaxRank:
                    return "prep.error.max_rank";
                case PrepResult.NotSameUnit:
                    return "prep.error.cannot_train";
                case PrepResult.InvalidCell:
                case PrepResult.InvalidBenchSlot:
                case PrepResult.InvalidCard:
                case PrepResult.InvalidGear:
                    return "prep.error.invalid";
                case PrepResult.NoFreeGearSlot:
                    return "prep.error.no_gear_slot";
                case PrepResult.NotPromotable:
                    return "prep.error.not_promotable";
                case PrepResult.AlreadyPromoted:
                    return "prep.error.already_promoted";
                case PrepResult.NoSuchOption:
                    return "prep.error.no_such_option";
                case PrepResult.NotRetrainable:
                    return "prep.error.not_retrainable";
                case PrepResult.RetrainUsed:
                    return "prep.error.retrain_used";
                case PrepResult.CannotLock:
                    return "dice.error.cannot_hold";
                case PrepResult.LastUnlockedDie:
                    return "dice.error.last_free_die";
                case PrepResult.GearPickOpen:
                    return "dice.error.gear_pick_open";
                case PrepResult.DragOntoUnit:
                    return "dice.hint.drag_training";
                case PrepResult.NoUnitToTrain:
                    return "dice.error.no_unit_to_train";
                default:
                    throw new ArgumentOutOfRangeException(nameof(result), result, "Unknown prep result.");
            }
        }
    }
}
