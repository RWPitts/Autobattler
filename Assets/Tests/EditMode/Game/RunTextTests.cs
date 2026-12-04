using System;
using Autobattler.Run;
using NUnit.Framework;

namespace Autobattler.Tests
{
    /// <summary>Checks the texts the run screens look up by what the rules say (a stop's kind, a refused action) all exist in Text.csv.</summary>
    public class RunTextTests
    {
        [SetUp]
        public void ReadTheTextFileAgain()
        {
            GameText.Reload();
        }

        [Test]
        public void EveryStopKindHasANameAndAStyleClass()
        {
            foreach (StopType type in Enum.GetValues(typeof(StopType)))
            {
                Assert.IsFalse(StopKinds.NameOf(type).StartsWith("#"), type.ToString());
                StringAssert.StartsWith("stop--", StopKinds.StyleClassOf(type));
            }
        }

        [Test]
        public void EveryStopWithoutAnEnemyHasAHint()
        {
            foreach (StopType type in new[] { StopType.Event, StopType.Merchant, StopType.Camp })
            {
                Assert.IsFalse(GameText.Get(StopKinds.HintKeyOf(type)).StartsWith("#"), type.ToString());
            }
        }

        [Test]
        public void StopKindsHaveDistinctStyleClasses()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (StopType type in Enum.GetValues(typeof(StopType)))
            {
                Assert.IsTrue(seen.Add(StopKinds.StyleClassOf(type)), type.ToString());
            }
        }

        [Test]
        public void EveryRefusedRunActionHasAMessage()
        {
            foreach (RunResult result in Enum.GetValues(typeof(RunResult)))
            {
                if (result != RunResult.Ok)
                {
                    Assert.IsFalse(RunMessages.For(result).StartsWith("#"), result.ToString());
                }
            }
        }

        [Test]
        public void TheTextsOfTheMapAndTheStartScreenExist()
        {
            foreach (string key in new[]
            {
                "start.title", "start.subtitle", "start.new_run", "start.continue", "start.save_invalid", "confirm.new_run", "confirm.new_run.yes",
                "common.cancel", "map.stops_to_boss", "map.stops_to_boss_one", "prep.boss_fight", "map.hint.first", "map.hint.next", "map.legend",
                "preview.title_fight", "preview.title_elite", "preview.title_boss", "merchant.title", "merchant.buy", "merchant.leave",
                "reward.title", "reward.take", "reward.skip", "reward.free", "army.title",
                "camp.title", "camp.text", "camp.rest", "camp.rest_desc", "camp.train", "camp.train_desc", "camp.xp_gained",
                "end.victory", "end.defeat", "end.stops_travelled", "end.fights_won", "end.fights_lost", "end.back",
                "result.gold_gained", "result.fallen_note", "result.hearts_paid", "result.retry", "result.retry_note",
                "prep.error.not_enough_hearts", "release.hearts", "release.hearts_one", "hearts.gained", "hearts.spent",
                "fallen.title", "fallen.text", "fallen.bring_back", "fallen.bring_back_one", "fallen.coming_back", "fallen.let_go",
                "fallen.hearts_left", "fallen.hint_undecided", "fallen.hint_must_bring_back", "fallen.confirm",
            })
            {
                Assert.IsFalse(GameText.Get(key).StartsWith("#"), key);
            }
        }
    }
}
