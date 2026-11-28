using System;
using Autobattler.Run;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The start screen: New Run, and Continue when a valid save exists, then Options and Quit. New Run opens the mode
    /// picker (Shop or Dice, and Back). A save that cannot be loaded gets a message and no Continue. Starting a new run
    /// over a valid save asks first.
    /// </summary>
    public sealed class StartScreen
    {
        private readonly VisualElement screen;
        private readonly VisualElement menu;
        private readonly VisualElement modes;
        private readonly Button continueRun;
        private readonly Label message;
        private readonly ConfirmDialog confirm;
        private readonly Action<RunMode> onNewRun;
        private SaveStatus status;

        public StartScreen(VisualElement root, ConfirmDialog confirm, Action<RunMode> onNewRun, Action onContinue, Action onOptions, Action onQuit)
        {
            this.confirm = confirm;
            this.onNewRun = onNewRun;
            screen = root.Q("start-screen");
            screen.Q<Label>("start-title").text = GameText.Get("start.title");
            screen.Q<Label>("start-subtitle").text = GameText.Get("start.subtitle");
            menu = screen.Q("start-menu");
            modes = screen.Q("start-modes");

            Button newRun = screen.Q<Button>("start-new");
            newRun.text = GameText.Get("start.new_run");
            newRun.clicked += () => ShowModes(true);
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

            modes.Q<Label>("start-mode-title").text = GameText.Get("start.mode_title");
            SetUpModeCard("start-mode-shop", "start.mode_shop", "start.mode_shop_desc", RunMode.Shop);
            SetUpModeCard("start-mode-dice", "start.mode_dice", "start.mode_dice_desc", RunMode.Dice);
            Button back = modes.Q<Button>("start-mode-back");
            back.text = GameText.Get("start.mode_back");
            back.clicked += () => ShowModes(false);
        }

        /// <summary>Shows the screen for a save of this status.</summary>
        public void Show(SaveStatus saveStatus)
        {
            status = saveStatus;
            continueRun.style.display = status == SaveStatus.Valid ? DisplayStyle.Flex : DisplayStyle.None;
            bool hasProblem = status == SaveStatus.Invalid || status == SaveStatus.OldVersion;
            message.text = status == SaveStatus.OldVersion ? GameText.Get("start.save_old") : status == SaveStatus.Invalid ? GameText.Get("start.save_invalid") : string.Empty;
            message.style.display = hasProblem ? DisplayStyle.Flex : DisplayStyle.None;
            confirm.Hide();
            ShowModes(false);
            screen.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            screen.style.display = DisplayStyle.None;
        }

        private void SetUpModeCard(string cardName, string nameKey, string descriptionKey, RunMode mode)
        {
            Button card = modes.Q<Button>(cardName);
            card.Q<Label>("start-mode-name").text = GameText.Get(nameKey);
            card.Q<Label>("start-mode-desc").text = GameText.Get(descriptionKey);
            card.clicked += () => Choose(mode);
        }

        /// <summary>Swaps the menu buttons for the mode picker, or back.</summary>
        private void ShowModes(bool show)
        {
            menu.style.display = show ? DisplayStyle.None : DisplayStyle.Flex;
            modes.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void Choose(RunMode mode)
        {
            if (status == SaveStatus.Valid)
            {
                confirm.Ask(GameText.Get("confirm.new_run"), GameText.Get("confirm.new_run.yes"), () => onNewRun(mode));
            }
            else
            {
                onNewRun(mode);
            }
        }
    }
}
