namespace Autobattler
{
    /// <summary>One thing on screen that Esc closes: the pause menu, the options, a confirm card.</summary>
    public interface IMenuLayer
    {
        /// <summary>Closes the layer. It should tell <see cref="MenuLayers.Closed"/> as it does.</summary>
        void Close();
    }
}
