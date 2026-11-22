using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>A small "are you sure" card over everything: a line of text, a confirming button and a Cancel button.</summary>
    public sealed class ConfirmDialog
    {
        private readonly VisualElement overlay;
        private readonly Label text;
        private readonly Button yes;
        private Action onYes;

        public ConfirmDialog(VisualElement root)
        {
            overlay = root.Q("confirm-overlay");
            text = overlay.Q<Label>("confirm-text");
            yes = overlay.Q<Button>("confirm-yes");
            Button no = overlay.Q<Button>("confirm-no");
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
        }

        public void Hide()
        {
            onYes = null;
            overlay.style.display = DisplayStyle.None;
        }

        private void Confirm()
        {
            Action action = onYes;
            Hide();
            action?.Invoke();
        }
    }
}
