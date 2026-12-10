using NUnit.Framework;
using UnityEngine.UIElements;

namespace Autobattler.Tests
{
    /// <summary>The confirm card counts as a menu layer while it shows, so Esc closes it before anything under it.</summary>
    public class ConfirmDialogTests
    {
        private MenuLayers layers;
        private ConfirmDialog dialog;
        private int confirmed;

        [SetUp]
        public void BuildADialog()
        {
            var root = new VisualElement();
            var overlay = new VisualElement { name = "confirm-overlay" };
            overlay.Add(new Label { name = "confirm-text" });
            overlay.Add(new Button { name = "confirm-yes" });
            overlay.Add(new Button { name = "confirm-no" });
            root.Add(overlay);
            layers = new MenuLayers();
            dialog = new ConfirmDialog(root, layers);
            confirmed = 0;
        }

        [Test]
        public void ANewDialogIsClosedAndNotALayer()
        {
            Assert.That(dialog.IsOpen, Is.False);
            Assert.That(layers.IsAnyOpen, Is.False);
        }

        [Test]
        public void AskingOpensItAsALayer()
        {
            dialog.Ask("Sure?", "Yes", () => confirmed++);

            Assert.That(dialog.IsOpen, Is.True);
            Assert.That(layers.Top, Is.SameAs(dialog));
        }

        [Test]
        public void EscClosesItWithoutConfirming()
        {
            int cancelled = 0;
            dialog.OnCancelled += () => cancelled++;
            dialog.Ask("Sure?", "Yes", () => confirmed++);

            Assert.That(layers.Back(), Is.True);

            Assert.That(dialog.IsOpen, Is.False);
            Assert.That(layers.IsAnyOpen, Is.False);
            Assert.That(confirmed, Is.EqualTo(0));
            Assert.That(cancelled, Is.EqualTo(1));
        }

        [Test]
        public void HidingItLeavesTheStack()
        {
            int cancelled = 0;
            dialog.OnCancelled += () => cancelled++;
            dialog.Ask("Sure?", "Yes", () => confirmed++);

            dialog.Hide();

            Assert.That(dialog.IsOpen, Is.False);
            Assert.That(layers.IsAnyOpen, Is.False);
            Assert.That(cancelled, Is.EqualTo(0));
        }

        [Test]
        public void ADialogWithoutLayersStillWorks()
        {
            var root = new VisualElement();
            var overlay = new VisualElement { name = "confirm-overlay" };
            overlay.Add(new Label { name = "confirm-text" });
            overlay.Add(new Button { name = "confirm-yes" });
            overlay.Add(new Button { name = "confirm-no" });
            root.Add(overlay);
            var alone = new ConfirmDialog(root);

            alone.Ask("Sure?", "Yes", () => confirmed++);

            Assert.That(alone.IsOpen, Is.True);
            alone.Hide();
            Assert.That(alone.IsOpen, Is.False);
        }
    }
}
