using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The pause menu, the options and their "are you sure" card, on top of everything in a scene (Menus.uxml, a UIDocument
    /// that sorts above the scene's own). Esc and the gamepad's Start close the newest open layer, or open the pause menu
    /// when none is open and the scene allows it. The scene says what it allows and what leaving does through an
    /// <see cref="IGameMenuHost"/>. While a layer is open nothing behind it can be clicked, because the backdrop catches the pointer.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class GameMenus : MonoBehaviour
    {
        [SerializeField, Tooltip("The Pause action of the input actions (Esc, gamepad Start).")]
        private InputActionReference pauseAction;

        [SerializeField, Tooltip("Plays the menu sounds and holds the audio mixer the volume sliders set.")]
        private SoundPlayer sounds;

        [SerializeField, Tooltip("How the menus fade and grow in and out.")]
        private MenuFeedbackSettings feedback = new MenuFeedbackSettings();

        private IGameMenuHost host;
        private PauseMenu pause;
        private OptionsMenu options;
        private ConfirmDialog confirm;

        /// <summary>The open menu layers. A scene's own cards (like a confirm card) join it so Esc closes them first.</summary>
        public MenuLayers Layers { get; } = new MenuLayers();

        /// <summary>True while a menu layer is open: everything behind should ignore input.</summary>
        public bool IsOpen => Layers.IsAnyOpen;

        /// <summary>Tells the menus which scene they are in. Until then Esc can close layers but not open the pause menu.</summary>
        public void Attach(IGameMenuHost menuHost)
        {
            host = menuHost;
        }

        /// <summary>Opens the options (from the start screen, or over the pause menu).</summary>
        public void OpenOptions()
        {
            if (options.IsOpen)
            {
                return;
            }

            pause.Cover(true);
            options.Open();
        }

        public void QuitGame()
        {
            GameQuit.Now();
        }

        private void Start()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement.Q("menus-root");
            GameSettings settings = GameOptions.Current;
            AudioSettingsApplier.Apply(sounds.Mixer, settings);

            var backdrop = new MenuBackdrop(root.Q("menu-backdrop"), feedback);
            var context = new MenuContext(Layers, backdrop, feedback, sounds);
            confirm = new ConfirmDialog(root, Layers);
            pause = new PauseMenu(root.Q("pause-instance"), context);
            confirm.OnCancelled += () => pause.Cover(false, focusAbandon: true);
            options = new OptionsMenu(root.Q("options-instance"), context, settings, sounds.Mixer);

            pause.OnOpened += () => host?.PauseChanged(true);
            pause.OnClosed += () => host?.PauseChanged(false);
            pause.OnOptionsClicked += OpenOptions;
            pause.OnAbandonClicked += AskAbandon;
            pause.OnQuitToStartClicked += QuitToStart;
            pause.OnQuitGameClicked += QuitGame;
            options.OnClosed += () => pause.Cover(false);
        }

        private void OnEnable()
        {
            pauseAction.action.performed += OnPausePressed;
            pauseAction.action.Enable();
        }

        private void OnDisable()
        {
            pauseAction.action.performed -= OnPausePressed;
        }

        private void OnPausePressed(InputAction.CallbackContext context)
        {
            if (pause == null || Layers.Back())
            {
                return;
            }

            if (host != null && host.CanPause)
            {
                pause.Open(host.HasRun);
            }
        }

        private void AskAbandon()
        {
            pause.Cover(true);
            confirm.Ask(GameText.Get("confirm.abandon"), GameText.Get("confirm.abandon.yes"), Abandon, GameText.Get("confirm.abandon.title"));
        }

        private void Abandon()
        {
            pause.Close();
            host.AbandonRun();
        }

        private void QuitToStart()
        {
            pause.Close();
            host.QuitToStart();
        }
    }
}
