using Autobattler.Run;

namespace Autobattler
{
    /// <summary>
    /// Opens the promotion choice by itself once, the first time a unit may pick its branch, so the player learns it
    /// exists. Whether that happened is kept in the settings storage, so it is taught once per player, not per run.
    /// </summary>
    public sealed class PromotionTeaching
    {
        private const string SHOWN_KEY = "promotion_first_popup_shown";

        private readonly ISettingsStorage storage;

        public PromotionTeaching(ISettingsStorage storage)
        {
            this.storage = storage;
        }

        /// <summary>Whether the choice was already taught.</summary>
        public bool IsDone => storage.TryGetInt(SHOWN_KEY, out int shown) && shown == 1;

        /// <summary>The unit to teach the choice with, or null when it was already taught or no unit may pick yet.</summary>
        public Slot? UnitToTeach(Roster roster)
        {
            return IsDone ? null : roster.FirstPromotable();
        }

        /// <summary>Remembers that the choice was taught, for good.</summary>
        public void MarkDone()
        {
            storage.SetInt(SHOWN_KEY, 1);
            storage.Flush();
        }
    }
}
