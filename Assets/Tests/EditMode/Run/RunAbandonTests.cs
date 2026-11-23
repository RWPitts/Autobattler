using System.Collections.Generic;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestPlay;

namespace Autobattler.Run.Tests
{
    /// <summary>Giving a run up from the pause menu: it ends as a defeat, the same way losing every unit does.</summary>
    public class RunAbandonTests
    {
        [Test]
        public void AbandoningARunOnTheMapEndsItAsALoss()
        {
            RunState run = NewRun();

            run.Abandon();

            Assert.That(run.Phase, Is.EqualTo(RunPhase.Over));
            Assert.That(run.Status, Is.EqualTo(RunStatus.Lost));
        }

        [Test]
        public void AbandoningAtAFightStopEndsItAsALossToo()
        {
            RunState run = NewRun();
            run.MoveTo(run.Choices[0]);

            run.Abandon();

            Assert.That(run.Phase, Is.EqualTo(RunPhase.Over));
            Assert.That(run.Status, Is.EqualTo(RunStatus.Lost));
        }

        [Test]
        public void AbandoningRaisesTheChangeEventOnceSoTheSaveCanBeDeleted()
        {
            RunState run = NewRun();
            var phases = new List<RunPhase>();
            run.OnChanged += () => phases.Add(run.Phase);

            run.Abandon();

            Assert.That(phases, Is.EqualTo(new[] { RunPhase.Over }));
        }

        [Test]
        public void AbandoningARunThatIsOverDoesNothing()
        {
            RunState run = NewRun();
            run.Abandon();
            int version = run.Version;

            run.Abandon();

            Assert.That(run.Version, Is.EqualTo(version));
            Assert.That(run.Status, Is.EqualTo(RunStatus.Lost));
        }
    }
}
