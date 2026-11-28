using System;
using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The juice of the prep screen: every prep action answers with a few kinds of feedback (motion, sound, a number
    /// that ticks, particles) so the player sees and hears what happened. It only shows the state: it listens to the
    /// <see cref="PrepState"/> events for what the rules decided (a landing, a training, a rank-up, a level-up, a new shop) and is
    /// told by <see cref="PrepCommands"/> about the actions the rules cannot describe (a sale, a move, a refusal).
    /// </summary>
    public sealed class PrepFeedback : IDisposable
    {
        private readonly BattleFlow loop;
        private readonly PanelEffects effects;
        private readonly TopBarView topBar;
        private readonly ShopView shop;
        private readonly DiceTrayView diceTray;
        private readonly BenchView bench;
        private readonly SlotViews views;
        private readonly SoundPlayer sounds;
        private readonly PrepFeedbackSettings settings;
        private readonly TrainEffect trainEffect;
        private readonly SellEffect sellEffect;
        private readonly HealEffect healEffect;
        private readonly LevelUpEffect levelUpEffect;

        private List<VisualElement> outgoingCards;
        private bool isLevelUpPending;
        private bool isShopRefreshPending;

        public PrepFeedback(BattleFlow loop, VisualElement root, PanelEffects effects, TopBarView topBar, ShopView shop, DiceTrayView diceTray, BenchView bench, SlotViews views, SoundPlayer sounds, ScreenShake shake, PrepFeedbackSettings settings)
        {
            this.loop = loop;
            this.effects = effects;
            this.topBar = topBar;
            this.shop = shop;
            this.diceTray = diceTray;
            this.bench = bench;
            this.views = views;
            this.sounds = sounds;
            this.settings = settings;
            trainEffect = new TrainEffect(effects, views, sounds, shake, root, settings.Train);
            sellEffect = new SellEffect(effects, topBar.Gold, settings.Sell);
            healEffect = new HealEffect(effects, settings.Heal);
            levelUpEffect = new LevelUpEffect(root.Q<Label>("levelup-label"), topBar.XpBar, topBar.UnitsChip, topBar.LevelChip, sounds, settings.LevelUp);
            Dice = new DiceFeedback(loop, effects, diceTray, shop, views, sounds, settings.Dice);

            loop.State.OnUnitBought += HandleUnitBought;
            loop.State.OnTrained += HandleTrained;
            loop.State.OnRankedUp += HandleRankedUp;
            loop.State.OnLeveledUp += HandleLeveledUp;
            loop.State.OnShopRefreshed += HandleShopRefreshed;
        }

        /// <summary>The juice of a Dice run's Recruit dice.</summary>
        public DiceFeedback Dice { get; }

        public void Dispose()
        {
            Dice.Dispose();
            if (loop.State == null)
            {
                return;
            }

            loop.State.OnUnitBought -= HandleUnitBought;
            loop.State.OnTrained -= HandleTrained;
            loop.State.OnRankedUp -= HandleRankedUp;
            loop.State.OnLeveledUp -= HandleLeveledUp;
            loop.State.OnShopRefreshed -= HandleShopRefreshed;
        }

        /// <summary>The prep screen has just appeared: play what happened while it was hidden (a level-up or a new shop after the fight).</summary>
        public void PrepShown()
        {
            if (isLevelUpPending)
            {
                isLevelUpPending = false;
                levelUpEffect.Play();
            }

            if (isShopRefreshPending)
            {
                isShopRefreshPending = false;
                PlayNewCards();
            }

            Dice.PrepShown();
        }

        /// <summary>A card was bought.</summary>
        public void CardBought()
        {
            sounds.Play(SoundCue.Coin);
        }

        /// <summary>A unit was sold.</summary>
        public void Sold(Slot slot, OwnedUnit unit)
        {
            sounds.Play(SoundCue.CoinSell);
            UnitAsset asset = loop.Catalog.Get(unit.Entry.Id);
            sellEffect.Play(views.RectOf(slot), asset.PortraitSprite, asset.IconTint(loop.PlayerColor), unit.SellPrice);
        }

        /// <summary>A Wounded unit was healed: a green flash over it, a sound (the hearts counter dips on its own as the redraw shows the new number).</summary>
        public void Healed(Slot slot)
        {
            sounds.Play(SoundCue.UnitHealed);
            healEffect.Play(views.RectOf(slot));
        }

        /// <summary>A heal was refused for lack of hearts: the buzz and a shake of the hearts counter.</summary>
        public void HealRefused()
        {
            sounds.Play(SoundCue.Error);
            PanelMotion.Shake(topBar.Hearts.Element, settings.Failure.ShakeSeconds, settings.Failure.ShakePixels);
        }

        /// <summary>A unit moved (or swapped) from one slot to another.</summary>
        public void Moved(Slot from, Slot to)
        {
            sounds.Play(SoundCue.Thud);
            views.Squash(to);
            if (loop.State.Roster.Get(from) != null)
            {
                views.Squash(from);
            }
        }

        /// <summary>Call just before a reroll: the cards now showing are copied so they can slide away.</summary>
        public void RerollStarting()
        {
            DiscardOutgoingCards();
            outgoingCards = shop.CopyCards(effects);
        }

        /// <summary>The reroll was refused: the copies of the cards are not needed.</summary>
        public void RerollRefused()
        {
            DiscardOutgoingCards();
        }

        public void FreezeToggled()
        {
            sounds.Play(SoundCue.Ice);
            shop.PopButton(shop.FreezeButton);
            if (loop.State.Shop.IsFrozen)
            {
                shop.SparkleCards(effects);
            }
        }

        public void XpBought()
        {
            sounds.Play(SoundCue.XpGain);
            topBar.XpBar.Flash();
            shop.PopButton(shop.XpButton);
        }

        /// <summary>An action was refused: a buzz, and the part of the screen it was about shakes.</summary>
        public void Failed(PrepResult result)
        {
            sounds.Play(SoundCue.Error);
            VisualElement shaken = ShakenBy(result);
            if (shaken != null)
            {
                PanelMotion.Shake(shaken, settings.Failure.ShakeSeconds, settings.Failure.ShakePixels);
            }
        }

        private VisualElement ShakenBy(PrepResult result)
        {
            switch (result)
            {
                case PrepResult.NotEnoughGold:
                    return topBar.Gold.Element;
                case PrepResult.BenchFull:
                    return bench.Element;
                case PrepResult.BoardFull:
                    return topBar.UnitsChip;
                case PrepResult.MaxLevel:
                    return topBar.LevelChip;
                case PrepResult.NoRollsLeft:
                    return diceTray.RollsElement;
                default:
                    return null;
            }
        }

        private void HandleUnitBought(Slot slot)
        {
            views.Pop(slot);
        }

        private void HandleTrained(TrainInfo training)
        {
            UnitAsset asset = loop.Catalog.Get(training.Entry.Id);
            trainEffect.Play(training, asset.PortraitSprite, asset.IconTint(loop.PlayerColor));
        }

        /// <summary>A unit ranked up from the fight that just ended: its unit on the fight screen shows the new rank with a flourish.</summary>
        private void HandleRankedUp(Slot slot, int rank)
        {
            if (loop.Phase != BattlePhase.Prep)
            {
                loop.ShowRankUp(slot.Cell, rank);
            }
        }

        private void HandleLeveledUp(int level)
        {
            if (loop.Phase != BattlePhase.Prep)
            {
                isLevelUpPending = true;
                return;
            }

            levelUpEffect.Play();
        }

        private void HandleShopRefreshed()
        {
            if (outgoingCards != null)
            {
                shop.SlideOut(effects, outgoingCards);
                outgoingCards = null;
                PlayNewCards();
                return;
            }

            if (loop.Phase != BattlePhase.Prep)
            {
                isShopRefreshPending = true;
                return;
            }

            PlayNewCards();
        }

        private void PlayNewCards()
        {
            sounds.Play(SoundCue.Shuffle);
            shop.SlideIn();
        }

        private void DiscardOutgoingCards()
        {
            if (outgoingCards == null)
            {
                return;
            }

            foreach (VisualElement copy in outgoingCards)
            {
                effects.Discard(copy);
            }

            outgoingCards = null;
        }
    }
}
