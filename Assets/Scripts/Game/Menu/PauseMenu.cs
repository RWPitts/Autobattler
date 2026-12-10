using System;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The pause menu card (PauseMenu.uxml): Resume, Options, Abandon run, Quit to start screen and Quit game. It only
    /// shows itself and says which button was pressed; what a button does is decided by <see cref="GameMenus"/>.
    /// </summary>
    public sealed class PauseMenu : IMenuLayer
    {
        private readonly MenuContext context;
        private readonly MenuFade card;
        private readonly Button resume;
        private readonly Button options;
        private readonly Button abandon;

        public PauseMenu(VisualElement root, MenuContext context)
        {
            this.context = context;
            VisualElement cardElement = root.Q("pause-card");
            card = new MenuFade(cardElement, context.Feedback, true);
            card.HideNow();
            cardElement.Q<Label>("pause-title").text = GameText.Get("pause.title");

            resume = cardElement.Q<Button>("pause-resume");
            options = cardElement.Q<Button>("pause-options");
            abandon = cardElement.Q<Button>("pause-abandon");
            Button quitToStart = cardElement.Q<Button>("pause-quit-start");
            Button quitGame = cardElement.Q<Button>("pause-quit-game");

            context.Wire(resume, "pause.resume", Close, false);
            context.Wire(options, "pause.options", () => OnOptionsClicked?.Invoke(), false);
            context.Wire(abandon, "pause.abandon", () => OnAbandonClicked?.Invoke());
            context.Wire(quitToStart, "pause.quit_to_start", () => OnQuitToStartClicked?.Invoke());
            context.Wire(quitGame, "pause.quit_game", () => OnQuitGameClicked?.Invoke());
            quitGame.style.display = PlatformFeatures.CanQuit ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public event Action OnOpened;
        public event Action OnClosed;
        public event Action OnOptionsClicked;
        public event Action OnAbandonClicked;
        public event Action OnQuitToStartClicked;
        public event Action OnQuitGameClicked;

        public bool IsOpen { get; private set; }

        /// <summary>Opens the menu. <paramref name="hasRun"/> says whether there is a run to abandon.</summary>
        public void Open(bool hasRun)
        {
            if (IsOpen)
            {
                return;
            }

            IsOpen = true;
            abandon.style.display = hasRun ? DisplayStyle.Flex : DisplayStyle.None;
            context.Play(SoundCue.MenuOpen);
            context.Backdrop.Acquire();
            card.Show();
            context.Layers.Opened(this);
            MenuContext.FocusLater(resume);
            OnOpened?.Invoke();
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            context.Play(SoundCue.MenuClose);
            context.Backdrop.Release();
            card.Hide();
            context.Layers.Closed(this);
            OnClosed?.Invoke();
        }

        /// <summary>Hides the card while the options are open above it (the menu stays open: the game stays paused), and brings it back.</summary>
        public void Cover(bool isCovered, bool focusAbandon = false)
        {
            if (!IsOpen)
            {
                return;
            }

            if (isCovered)
            {
                card.Hide();
                return;
            }

            card.Show();
            MenuContext.FocusLater(focusAbandon ? abandon : options);
        }
    }
}
