using System;
using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// What a view of the player's party (the bench, the Armory, the unit list, the card's gear, gear dragging) needs,
    /// wherever it shows: the party itself, the unit art, the player's colour and whether the player may act on it now.
    /// The prep screen builds it from its battle loop; the map builds it from the run.
    /// </summary>
    public sealed class PartyContext
    {
        private readonly Func<PrepState> state;
        private readonly Func<bool> canAct;

        /// <param name="state">The party: read each time, since the screen's state may be swapped between fights.</param>
        /// <param name="catalog">The unit art and definitions.</param>
        /// <param name="playerColor">The colour the player's units are tinted with.</param>
        /// <param name="canAct">Whether gear can be moved and units trained or released right now (prep: during prep; map: while picking a stop).</param>
        public PartyContext(Func<PrepState> state, UnitCatalogAsset catalog, Color playerColor, Func<bool> canAct)
        {
            this.state = state;
            this.canAct = canAct;
            Catalog = catalog;
            PlayerColor = playerColor;
        }

        public PrepState State => state();
        public UnitCatalogAsset Catalog { get; }
        public Color PlayerColor { get; }
        public bool CanAct => canAct();
    }
}
