using System.Collections.Generic;
using NUnit.Framework;

namespace Autobattler.Tests
{
    /// <summary>The Esc stack: options close before the pause menu, the pause menu before the game.</summary>
    public class MenuLayersTests
    {
        private MenuLayers layers;
        private List<string> log;

        [SetUp]
        public void MakeEmptyLayers()
        {
            layers = new MenuLayers();
            log = new List<string>();
        }

        [Test]
        public void NothingOpenMeansEscHasNothingToClose()
        {
            Assert.That(layers.IsAnyOpen, Is.False);
            Assert.That(layers.Back(), Is.False);
        }

        [Test]
        public void EscClosesTheNewestLayerFirst()
        {
            var pause = new FakeLayer("pause", layers, log);
            var options = new FakeLayer("options", layers, log);
            layers.Opened(pause);
            layers.Opened(options);

            Assert.That(layers.Back(), Is.True);
            Assert.That(log, Is.EqualTo(new[] { "options" }));
            Assert.That(layers.Top, Is.SameAs(pause));

            Assert.That(layers.Back(), Is.True);
            Assert.That(log, Is.EqualTo(new[] { "options", "pause" }));
            Assert.That(layers.IsAnyOpen, Is.False);
            Assert.That(layers.Back(), Is.False);
        }

        [Test]
        public void ALayerThatClosesItselfLeavesTheStack()
        {
            var pause = new FakeLayer("pause", layers, log);
            layers.Opened(pause);

            layers.Closed(pause);

            Assert.That(layers.IsAnyOpen, Is.False);
        }

        [Test]
        public void ALayerThatForgetsToReportItsClosingIsStillRemovedByEsc()
        {
            var forgetful = new FakeLayer("forgetful", null, log);
            layers.Opened(forgetful);

            Assert.That(layers.Back(), Is.True);

            Assert.That(layers.IsAnyOpen, Is.False);
        }

        [Test]
        public void AnOpenLayerOpenedAgainMovesToTheTopWithoutDoubling()
        {
            var pause = new FakeLayer("pause", layers, log);
            var confirm = new FakeLayer("confirm", layers, log);
            layers.Opened(pause);
            layers.Opened(confirm);

            layers.Opened(pause);

            Assert.That(layers.Count, Is.EqualTo(2));
            Assert.That(layers.Top, Is.SameAs(pause));
        }

        [Test]
        public void ClosingALayerThatIsNotOpenChangesNothing()
        {
            var pause = new FakeLayer("pause", layers, log);
            int changes = 0;
            layers.OnChanged += () => changes++;

            layers.Closed(pause);

            Assert.That(changes, Is.EqualTo(0));
        }

        [Test]
        public void TheChangeEventFiresWhenALayerOpensAndWhenItCloses()
        {
            var pause = new FakeLayer("pause", layers, log);
            int changes = 0;
            layers.OnChanged += () => changes++;

            layers.Opened(pause);
            layers.Back();

            Assert.That(changes, Is.EqualTo(2));
        }

        private sealed class FakeLayer : IMenuLayer
        {
            private readonly string name;
            private readonly MenuLayers owner;
            private readonly List<string> log;

            public FakeLayer(string name, MenuLayers owner, List<string> log)
            {
                this.name = name;
                this.owner = owner;
                this.log = log;
            }

            public void Close()
            {
                log.Add(name);
                owner?.Closed(this);
            }
        }
    }
}
