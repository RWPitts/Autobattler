using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The juice of gear on a party, on the prep screen and the map: equipping, moving, taking off and selling a piece
    /// each answer with a sound, a motion and something to see (the gold counter ticks on its own). The gear shop's own
    /// juice is <see cref="GearShopFeedback"/>. It is told what happened once the rules said yes.
    /// </summary>
    public sealed class GearFeedback
    {
        private readonly PartyContext party;
        private readonly GearFlight flight;
        private readonly PanelFloatText floatText;
        private readonly ArmoryStrip armory;
        private readonly IUnitViews views;
        private readonly UnitListView list;
        private readonly SoundPlayer sounds;
        private readonly GearFeedbackSettings settings;

        public GearFeedback(PartyContext party, PanelEffects effects, GearPictures pictures, ArmoryStrip armory, IUnitViews views, UnitListView list, SoundPlayer sounds, GearFeedbackSettings settings)
        {
            this.party = party;
            this.armory = armory;
            this.views = views;
            this.list = list;
            this.sounds = sounds;
            this.settings = settings;
            flight = new GearFlight(effects, pictures, settings);
            floatText = new PanelFloatText(effects, settings.SellFloatSeconds, settings.SellFloatPixels);
        }

        /// <summary>
        /// A piece went onto a unit (from the Armory or from another unit): it flies from where it was dropped to the unit,
        /// or to its unit list row when it was dropped on the list, and the unit squashes as its new pip (and the row's
        /// gear box) pops, with a clink.
        /// </summary>
        public void Equipped(Vector2 from, Slot unit, OwnedGear piece)
        {
            int pip = party.State.Roster.Get(unit).Gear.Count - 1;
            bool isToRow = list.Contains(from);
            flight.Fly(
                piece,
                from,
                () => (isToRow ? list.RectOf(unit) : views.RectOf(unit)).center,
                () =>
                {
                    sounds.Play(SoundCue.GearEquip);
                    if (party.State.Roster.Get(unit) != null)
                    {
                        views.Squash(unit);
                        views.PopGearPip(unit, pip, settings.PopSeconds, settings.PopOvershoot);
                        list.PopGearBox(unit, pip, settings.PopSeconds, settings.PopOvershoot);
                    }
                });
        }

        /// <summary>A worn piece was taken off: it flies back to its Armory chip, which pops, with a softer clink (the unit's pip empties as the screen redraws).</summary>
        public void Unequipped(Vector2 from, OwnedGear piece)
        {
            FlyToArmory(piece, from, SoundCue.GearUnequip);
        }

        /// <summary>A piece was sold: its picture shrinks into the drop point and the gold it gave rises there.</summary>
        public void Sold(Vector2 at, OwnedGear piece, int gold)
        {
            sounds.Play(SoundCue.CoinSell);
            flight.Shrink(piece, at);
            floatText.Show(at, GameText.Format("gear.sold", gold), settings.GoldColor);
        }

        /// <summary>Flies a piece to the newest Armory chip (where it was just added) and pops that chip, with the <paramref name="landing"/> sound if any.</summary>
        public void FlyToArmory(OwnedGear piece, Vector2 from, SoundCue? landing)
        {
            int chip = party.State.Armory.Pieces.Count - 1;
            VisualElement waiting = armory.ChipAt(chip);
            if (waiting != null)
            {
                waiting.style.scale = new Scale(Vector3.zero);
            }

            flight.Fly(
                piece,
                from,
                () => armory.ChipCenter(chip),
                () =>
                {
                    if (landing.HasValue)
                    {
                        sounds.Play(landing.Value);
                    }

                    VisualElement landed = armory.ChipAt(chip);
                    if (landed != null)
                    {
                        PanelMotion.Pop(landed, settings.PopSeconds, settings.PopOvershoot);
                    }
                });
        }
    }
}
