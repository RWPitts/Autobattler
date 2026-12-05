using Autobattler.Run;

namespace Autobattler
{
    /// <summary>
    /// The juice of the gear shop on the prep screen: buying a card, and its Reroll and Freeze buttons each answer with a
    /// sound, a motion and something to see. A bought piece flies to the Armory through <see cref="GearFeedback"/>.
    /// </summary>
    public sealed class GearShopFeedback
    {
        private readonly GearFeedback gear;
        private readonly PanelEffects effects;
        private readonly GearShopView gearShop;
        private readonly ShopView shop;
        private readonly SoundPlayer sounds;
        private readonly GearFeedbackSettings settings;

        public GearShopFeedback(GearFeedback gear, PanelEffects effects, GearShopView gearShop, ShopView shop, SoundPlayer sounds, GearFeedbackSettings settings)
        {
            this.gear = gear;
            this.effects = effects;
            this.gearShop = gearShop;
            this.shop = shop;
            this.sounds = sounds;
            this.settings = settings;
        }

        /// <summary>A gear shop card was bought: a coin, the card flashes as it goes empty, and the piece flies to its new Armory chip, which pops.</summary>
        public void Bought(int card, OwnedGear piece)
        {
            sounds.Play(SoundCue.Coin);
            effects.Flash(gearShop.CardAt(card).worldBound, settings.BuyFlashColor, settings.BuyFlashSeconds);
            gear.FlyToArmory(piece, gearShop.PictureAt(card).worldBound.center, null);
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
    }
}
