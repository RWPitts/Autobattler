using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The juice of gear on the prep screen: buying, equipping, moving, taking off and selling a piece, and the gear
    /// shop's Reroll and Freeze each answer with a sound, a motion and something to see (the gold counter ticks on its
    /// own). <see cref="PrepCommands"/> tells it what happened once the rules said yes.
    /// </summary>
    public sealed class GearFeedback
    {
        private readonly BattleFlow loop;
        private readonly PanelEffects effects;
        private readonly GearFlight flight;
        private readonly PanelFloatText floatText;
        private readonly GearShopView gearShop;
        private readonly ShopView shop;
        private readonly ArmoryStrip armory;
        private readonly SlotViews views;
        private readonly UnitListView list;
        private readonly SoundPlayer sounds;
        private readonly GearFeedbackSettings settings;

        public GearFeedback(BattleFlow loop, PanelEffects effects, GearPictures pictures, GearShopView gearShop, ShopView shop, ArmoryStrip armory, SlotViews views, UnitListView list, SoundPlayer sounds, GearFeedbackSettings settings)
        {
            this.loop = loop;
            this.effects = effects;
            this.gearShop = gearShop;
            this.shop = shop;
            this.armory = armory;
            this.views = views;
            this.list = list;
            this.sounds = sounds;
            this.settings = settings;
            flight = new GearFlight(effects, pictures, settings);
            floatText = new PanelFloatText(effects, settings.SellFloatSeconds, settings.SellFloatPixels);
        }

        /// <summary>A gear shop card was bought: a coin, the card flashes as it goes empty, and the piece flies to its new Armory chip, which pops.</summary>
        public void Bought(int card, OwnedGear piece)
        {
            sounds.Play(SoundCue.Coin);
            effects.Flash(gearShop.CardAt(card).worldBound, settings.BuyFlashColor, settings.BuyFlashSeconds);
            FlyToArmory(piece, gearShop.PictureAt(card).worldBound.center, null);
        }

        /// <summary>
        /// A piece went onto a unit (from the Armory or from another unit): it flies from where it was dropped to the unit,
        /// or to its unit list row when it was dropped on the list, and the unit squashes as its new pip (and the row's
        /// gear box) pops, with a clink.
        /// </summary>
        public void Equipped(Vector2 from, Slot unit, OwnedGear piece)
        {
            int pip = loop.State.Roster.Get(unit).Gear.Count - 1;
            bool isToRow = list.Contains(from);
            flight.Fly(
                piece,
                from,
                () => (isToRow ? list.RectOf(unit) : views.RectOf(unit)).center,
                () =>
                {
                    sounds.Play(SoundCue.GearEquip);
                    if (loop.State.Roster.Get(unit) != null)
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

        /// <summary>The gear shop was rerolled: the cards flip open one after another, Reroll swells, and coins and a shuffle sound.</summary>
        public void Rerolled()
        {
            sounds.Play(SoundCue.Coin);
            sounds.Play(SoundCue.Shuffle);
            shop.PopButton(gearShop.RerollButton);
            for (int i = 0; i < gearShop.CardCount; i++)
            {
                PanelMotion.Flip(gearShop.CardAt(i), settings.CardFlipSeconds, i * settings.CardStaggerSeconds);
            }
        }

        /// <summary>The gear shop was frozen or thawed: an icy sound or a click, Freeze swells, and the cards swell one after another as they take or lose their icy tint.</summary>
        public void FreezeToggled(bool isFrozen)
        {
            sounds.Play(isFrozen ? SoundCue.Ice : SoundCue.LockClick);
            shop.PopButton(gearShop.FreezeButton);
            for (int i = 0; i < gearShop.CardCount; i++)
            {
                PanelMotion.Pulse(gearShop.CardAt(i), settings.CardFlipSeconds, settings.FreezePulseScale, i * settings.CardStaggerSeconds);
            }
        }

        /// <summary>Flies a piece to the newest Armory chip (where it was just added) and pops that chip, with the <paramref name="landing"/> sound if any.</summary>
        private void FlyToArmory(OwnedGear piece, Vector2 from, SoundCue? landing)
        {
            int chip = loop.State.Armory.Pieces.Count - 1;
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
