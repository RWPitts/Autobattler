using System.Collections.Generic;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestPlay;

namespace Autobattler.Run.Tests
{
    /// <summary>The same seed and the same actions give the same run: map, enemy groups, events, offers, shops.</summary>
    public class RunDeterminismTests
    {
        [Test]
        public void TheSameSeedGivesTheSameFreshRun()
        {
            Assert.That(Json(NewRun(77)), Is.EqualTo(Json(NewRun(77))));
        }

        [Test]
        public void DifferentSeedsGiveDifferentRuns()
        {
            var runs = new HashSet<string>();
            for (int seed = 0; seed < 30; seed++)
            {
                runs.Add(Json(NewRun(seed)));
            }

            Assert.That(runs.Count, Is.EqualTo(30));
        }

        [Test]
        public void TheSameSeedAndActionsGiveTheSameRunAtEveryStep()
        {
            for (int seed = 1; seed <= 8; seed++)
            {
                RunState first = NewRun(seed, RunTestContent.DefaultEvents());
                RunState second = NewRun(seed, RunTestContent.DefaultEvents());

                for (int step = 0; step < 60 && first.Status == RunStatus.InProgress; step++)
                {
                    PlayActions(first, 1, step);
                    PlayActions(second, 1, step);
                    Assert.That(Json(second), Is.EqualTo(Json(first)), "seed " + seed + " step " + step);
                }
            }
        }

        [Test]
        public void TheOffersTheyAreMadeOfDependOnlyOnTheSeedAndWhatHappened()
        {
            var firstOffers = new List<string>();
            var secondOffers = new List<string>();
            foreach ((RunState run, List<string> offers) in new[] { (NewRun(5), firstOffers), (NewRun(5), secondOffers) })
            {
                GoTo(run, StopType.Elite);
                run.ResolveFight(FightOutcome.Win);
                foreach (GearOffer offer in run.Offers)
                {
                    offers.Add(offer.Piece.ToString());
                }

                run.SkipReward();
                GoTo(run, StopType.Merchant);
                foreach (GearOffer offer in run.Offers)
                {
                    offers.Add(offer.Piece + "@" + offer.Price);
                }
            }

            Assert.That(firstOffers.Count, Is.EqualTo(RunRules.OFFER_SIZE - RunRules.ELITE_FACE_OFFERS + RunRules.MERCHANT_MASTERWORK_PIECES + RunRules.MERCHANT_ABILITY_PIECES));
            Assert.That(secondOffers, Is.EqualTo(firstOffers));
        }

        [Test]
        public void ADifferentChoiceChangesTheRunWhileTheSeedKeepsTheMap()
        {
            RunState first = NewRun(3);
            RunState second = NewRun(3);
            first.MoveTo(first.Choices[0]);
            second.MoveTo(second.Choices[1]);

            Assert.That(Json(first), Is.Not.EqualTo(Json(second)));
            Assert.That(JsonOfMap(first), Is.EqualTo(JsonOfMap(second)));
        }

        private static string JsonOfMap(RunState run)
        {
            return UnityEngine.JsonUtility.ToJson(run.Save().map);
        }
    }
}
