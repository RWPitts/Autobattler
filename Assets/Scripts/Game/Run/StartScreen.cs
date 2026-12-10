using System;
using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The start screen: New Run, and Continue when a valid save exists, then Options and Quit. A save that cannot be
    /// loaded gets a message and no Continue. Starting a new run over a valid save asks first.
    /// </summary>
    public sealed class StartScreen
    {
        private readonly VisualElement screen;
        private readonly Button newRun;
        private readonly Button continueRun;
        private readonly Label message;
        private readonly ConfirmDialog confirm;
        private readonly Action onNewRun;
        private SaveStatus status;

        public StartScreen(VisualElement root, ConfirmDialog confirm, Action onNewRun, Action onContinue, Action onOptions, Action onQuit)
        {
            this.confirm = confirm;
            this.onNewRun = onNewRun;
            screen = root.Q("start-screen");
            screen.Q("start-title").tooltip = GameText.Get("start.title");

            newRun = screen.Q<Button>("start-new");
            newRun.text = GameText.Get("start.new_run");
            newRun.clicked += StartNewRun;
            confirm.OnCancelled += () => MenuContext.FocusLater(newRun);
            continueRun = screen.Q<Button>("start-continue");
            continueRun.text = GameText.Get("start.continue");
            continueRun.clicked += () => onContinue();
            message = screen.Q<Label>("start-message");

            Button options = screen.Q<Button>("start-options");
            options.text = GameText.Get("start.options");
            options.clicked += () => onOptions();
            Button quit = screen.Q<Button>("start-quit");
            quit.text = GameText.Get("start.quit");
            quit.clicked += () => onQuit();
            quit.style.display = PlatformFeatures.CanQuit ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Shows the screen for a save of this status.</summary>
        public void Show(SaveStatus saveStatus)
        {
            status = saveStatus;
            bool canContinue = status == SaveStatus.Valid;
            continueRun.style.display = canContinue ? DisplayStyle.Flex : DisplayStyle.None;
            newRun.EnableInClassList("menu-button--quiet", canContinue);
            bool hasProblem = status == SaveStatus.Invalid || status == SaveStatus.OldVersion;
            message.text = status == SaveStatus.OldVersion ? GameText.Get("start.save_old") : status == SaveStatus.Invalid ? GameText.Get("start.save_invalid") : string.Empty;
            message.style.display = hasProblem ? DisplayStyle.Flex : DisplayStyle.None;
            confirm.Hide();
            screen.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            screen.style.display = DisplayStyle.None;
        }

        private void StartNewRun()
        {
            if (status == SaveStatus.Valid)
            {
                confirm.Ask(GameText.Get("confirm.new_run"), GameText.Get("confirm.new_run.yes"), onNewRun, GameText.Get("confirm.new_run.title"));
            }
            else
            {
                onNewRun();
            }
        }
    }
}
