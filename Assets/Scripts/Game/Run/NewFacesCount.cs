using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// The Dice tab's badge (GDD "Spare faces and the Dice tab", New faces): the spare faces earned since the tab was last
    /// opened. Swaps and placements keep the number of spares, so only an earned face raises it. Not saved: a loaded run
    /// starts at none.
    /// </summary>
    public sealed class NewFacesCount
    {
        private int countAtLastOpen;

        /// <summary>Marks every spare face as seen: on opening the tab, and on binding a run.</summary>
        public void MarkSeen(int spareCount)
        {
            countAtLastOpen = spareCount;
        }

        /// <summary>The badge's number for the spare faces held now.</summary>
        public int Of(int spareCount)
        {
            return Mathf.Max(0, spareCount - countAtLastOpen);
        }
    }
}
