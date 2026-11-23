using System.Collections.Generic;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    public class PrepStateTests
    {
        /// <summary>Plays a fixed list of actions and writes down the state (rotation, shop, gold, level) after each.</summary>
        private static List<string> Play(int seed)
        {
            var prep = new PrepState(TieredCatalog(), seed, 500);
            var log = new List<string>();
            void Note()
            {
                log.Add(string.Join("/", prep.Classes) + " | " + ShopText(prep) + " | gold " + prep.Gold + " | level " + prep.Party.Level);
            }

            Note();
            prep.Reroll();
            Note();
            prep.BuyCard(0);
            Note();
            prep.ToggleFreeze();
            prep.CompleteFight(FightOutcome.Win);
            Note();
            prep.CompleteFight(FightOutcome.Win);
            Note();
            prep.BuyXp();
            prep.BuyXp();
            Note();
            for (int i = 0; i < 6; i++)
            {
                prep.Reroll();
                prep.BuyCard(i % RunRules.SHOP_SIZE);
                prep.CompleteFight(FightOutcome.Win);
                Note();
            }

            return log;
        }

        [Test]
        public void TheSameSeedAndTheSameActionsGiveTheSameShops()
        {
            Assert.That(Play(21), Is.EqualTo(Play(21)));
        }

        [Test]
        public void DifferentSeedsGiveDifferentRuns()
        {
            Assert.That(Play(21), Is.Not.EqualTo(Play(22)));
        }

        [Test]
        public void SeedsGiveManyDifferentRotations()
        {
            var rotations = new HashSet<string>();
            for (int seed = 1; seed <= 30; seed++)
            {
                rotations.Add(string.Join("/", NewPrep(seed: seed).Classes));
            }

            Assert.That(rotations.Count, Is.GreaterThanOrEqualTo(10));
        }

        [Test]
        public void EverySuccessfulActionRaisesTheVersionAndTheEventOnce()
        {
            PrepState prep = NewPrep(gold: 100);
            int events = 0;
            prep.OnChanged += () => events++;
            int expected = 0;
            void ExpectOneChange()
            {
                expected++;
                Assert.That(prep.Version, Is.EqualTo(expected));
                Assert.That(events, Is.EqualTo(expected));
            }

            Assert.That(prep.BuyCard(0), Is.EqualTo(PrepResult.Ok));
            ExpectOneChange();
            Assert.That(prep.MoveUnit(Bench(0), Board(0, 0)), Is.EqualTo(PrepResult.Ok));
            ExpectOneChange();
            prep.ToggleFreeze();
            ExpectOneChange();
            Assert.That(prep.Reroll(), Is.EqualTo(PrepResult.Ok));
            ExpectOneChange();
            Assert.That(prep.BuyXp(), Is.EqualTo(PrepResult.Ok));
            ExpectOneChange();
            prep.CompleteFight(FightOutcome.Win);
            ExpectOneChange();
            prep.AddGold(1);
            ExpectOneChange();
            Assert.That(prep.SellUnit(Board(0, 0)), Is.EqualTo(PrepResult.Ok));
            ExpectOneChange();
        }

        [Test]
        public void RefusedActionsChangeNothingAndRaiseNoEvent()
        {
            PrepState prep = NewPrep(gold: 0);
            int events = 0;
            prep.OnChanged += () => events++;
            string shop = ShopText(prep);

            Assert.That(prep.BuyCard(0), Is.Not.EqualTo(PrepResult.Ok));
            Assert.That(prep.BuyCard(7), Is.EqualTo(PrepResult.InvalidCard));
            Assert.That(prep.Reroll(), Is.EqualTo(PrepResult.NotEnoughGold));
            Assert.That(prep.BuyXp(), Is.EqualTo(PrepResult.NotEnoughGold));
            Assert.That(prep.SellUnit(Bench(0)), Is.EqualTo(PrepResult.EmptySlot));
            Assert.That(prep.MoveUnit(Bench(0), Board(0, 0)), Is.EqualTo(PrepResult.EmptySlot));

            Assert.That(prep.Version, Is.EqualTo(0));
            Assert.That(events, Is.EqualTo(0));
            Assert.That(ShopText(prep), Is.EqualTo(shop));
        }
    }
}
