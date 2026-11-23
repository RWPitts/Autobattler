using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// A small "are you sure" card over everything: a line of text, a confirming button and a Cancel button. Given the
    /// scene's <see cref="MenuLayers"/> it counts as an open layer while it shows, so Esc closes it before anything under it.
    /// </summary>
    public sealed class ConfirmDialog : IMenuLayer
    {
        private readonly VisualElement overlay;
        private readonly MenuLayers layers;
        private readonly Label text;
        private readonly Button yes;
        private readonly Button no;
        private Action onYes;

        public ConfirmDialog(VisualElement root, MenuLayers layers = null)
        {
            this.layers = layers;
            overlay = root.Q("confirm-overlay");
            text = overlay.Q<Label>("confirm-text");
            yes = overlay.Q<Button>("confirm-yes");
            no = overlay.Q<Button>("confirm-no");
            no.text = GameText.Get("common.cancel");
            yes.clicked += Confirm;
            no.clicked += Hide;
            Hide();
        }

        public bool IsOpen => overlay.style.display == DisplayStyle.Flex;

        /// <summary>Asks the question; <paramref name="confirmed"/> runs only if the player presses the confirming button.</summary>
        public void Ask(string question, string yesText, Action confirmed)
        {
            text.text = question;
            yes.text = yesText;
            onYes = confirmed;
            overlay.style.display = DisplayStyle.Flex;
            layers?.Opened(this);
            no.schedule.Execute(() => no.Focus());
        }

        public void Hide()
        {
            onYes = null;
            overlay.style.display = DisplayStyle.None;
            layers?.Closed(this);
        }

        void IMenuLayer.Close()
        {
            Hide();
        }

        private void Confirm()
        {
            Action action = onYes;
            Hide();
            action?.Invoke();
        }
    }
}
