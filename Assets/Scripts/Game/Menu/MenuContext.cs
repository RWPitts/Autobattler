using System;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>What the menu cards share: the open layers, the backdrop, the feedback settings and the sounds. Also the one way a menu button is wired (its text, its click sound).</summary>
    public sealed class MenuContext
    {
        private readonly SoundPlayer sounds;

        public MenuContext(MenuLayers layers, MenuBackdrop backdrop, MenuFeedbackSettings feedback, SoundPlayer sounds)
        {
            Layers = layers;
            Backdrop = backdrop;
            Feedback = feedback;
            this.sounds = sounds;
        }

        public MenuLayers Layers { get; }
        public MenuBackdrop Backdrop { get; }
        public MenuFeedbackSettings Feedback { get; }

        public void Play(SoundCue cue)
        {
            if (sounds != null)
            {
                sounds.Play(cue);
            }
        }

        /// <summary>Gives a button its text and makes a click play the tick sound and then run <paramref name="action"/>. A click that opens or closes a card has its own sound: pass false.</summary>
        public void Wire(Button button, string textKey, Action action, bool clickSound = true)
        {
            button.text = GameText.Get(textKey);
            button.clicked += () =>
            {
                if (clickSound)
                {
                    Play(SoundCue.MenuClick);
                }

                action();
            };
        }

        /// <summary>Puts the keyboard and gamepad focus on a button once its card is on screen (a hidden element cannot take focus yet).</summary>
        public static void FocusLater(Button button)
        {
            button.schedule.Execute(() => button.Focus());
        }
    }
}
