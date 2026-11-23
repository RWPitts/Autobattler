using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The dimmed, click-blocking backdrop behind the menu cards. Every card that opens takes it and every card that closes
    /// gives it back, so it fades in with the first card and out with the last and never doubles up when the options open over the pause menu.
    /// </summary>
    public sealed class MenuBackdrop
    {
        private readonly MenuFade fade;
        private int users;

        public MenuBackdrop(VisualElement backdrop, MenuFeedbackSettings settings)
        {
            fade = new MenuFade(backdrop, settings, false);
            fade.HideNow();
        }

        public void Acquire()
        {
            users++;
            if (users == 1)
            {
                fade.Show();
            }
        }

        public void Release()
        {
            if (users == 0)
            {
                return;
            }

            users--;
            if (users == 0)
            {
                fade.Hide();
            }
        }
    }
}
