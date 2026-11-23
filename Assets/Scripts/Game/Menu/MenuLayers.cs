using System;
using System.Collections.Generic;

namespace Autobattler
{
    /// <summary>
    /// The layers that are open, in the order they opened. Esc (<see cref="Back"/>) closes the newest one: options before
    /// the pause menu, the pause menu before the game. While any layer is open, nothing behind them should react to input.
    /// </summary>
    public sealed class MenuLayers
    {
        private readonly List<IMenuLayer> open = new List<IMenuLayer>();

        /// <summary>Raised when a layer opens or closes.</summary>
        public event Action OnChanged;

        public bool IsAnyOpen => open.Count > 0;

        public int Count => open.Count;

        /// <summary>The newest open layer, or null.</summary>
        public IMenuLayer Top => open.Count > 0 ? open[open.Count - 1] : null;

        /// <summary>A layer opened (or came back to the top).</summary>
        public void Opened(IMenuLayer layer)
        {
            open.Remove(layer);
            open.Add(layer);
            OnChanged?.Invoke();
        }

        /// <summary>A layer closed. A layer that is not open is ignored.</summary>
        public void Closed(IMenuLayer layer)
        {
            if (open.Remove(layer))
            {
                OnChanged?.Invoke();
            }
        }

        /// <summary>Closes the newest layer. False when none is open (Esc then has nothing to close).</summary>
        public bool Back()
        {
            IMenuLayer top = Top;
            if (top == null)
            {
                return false;
            }

            top.Close();
            Closed(top);
            return true;
        }
    }
}
