using System;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The start screen: New Run, and Continue when a valid save exists. A save that cannot be loaded gets a message and
    /// no Continue. Starting a new run over a valid save asks first.
    /// </summary>
    public sealed class StartScreen
    {
        private readonly VisualElement screen;
        private readonly Button newRun;
        private readonly Button continueRun;
        private readonly Label message;
        private readonly ConfirmDialog confirm;
        private SaveStatus status;

        public StartScreen(VisualElement root, ConfirmDialog confirm, Action onNewRun, Action onContinue)
        {
            screen = root.Q("start-screen");
            screen.Q<Label>("start-title").text = GameText.Get("start.title");
            screen.Q<Label>("start-subtitle").text = GameText.Get("start.subtitle");
            newRun = screen.Q<Button>("start-new");
            newRun.text = GameText.Get("start.new_run");
            continueRun = screen.Q<Button>("start-continue");
            continueRun.text = GameText.Get("start.continue");
            message = screen.Q<Label>("start-message");
            this.confirm = confirm;

            newRun.clicked += () =>
            {
                if (status == SaveStatus.Valid)
                {
                    confirm.Ask(GameText.Get("confirm.new_run"), GameText.Get("confirm.new_run.yes"), onNewRun);
                }
                else
                {
                    onNewRun();
                }
            };
            continueRun.clicked += () => onContinue();
        }

        /// <summary>Shows the screen for a save of this status.</summary>
        public void Show(SaveStatus saveStatus)
        {
            status = saveStatus;
            continueRun.style.display = status == SaveStatus.Valid ? DisplayStyle.Flex : DisplayStyle.None;
            message.text = status == SaveStatus.Invalid ? GameText.Get("start.save_invalid") : string.Empty;
            message.style.display = status == SaveStatus.Invalid ? DisplayStyle.Flex : DisplayStyle.None;
            confirm.Hide();
            screen.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            screen.style.display = DisplayStyle.None;
        }
    }
}
