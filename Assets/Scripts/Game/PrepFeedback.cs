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
    /// <see cref="PrepState"/> events for what the rules decided (a landing, a training, a rank-up, a level-up, a new throw) and is
    /// told by <see cref="PrepCommands"/> about the actions the rules cannot describe (a release, a move, a refusal).
    /// </summary>
    public sealed class PrepFeedback : IPartyFeedback, IDisposable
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
        private readonly ReleaseEffect releaseEffect;
        private readonly LevelUpEffect levelUpEffect;

        private bool isLevelUpPending;

        public PrepFeedback(BattleFlow loop, VisualElement root, PanelEffects effects, TopBarView topBar, ShopView shop, DiceTrayView diceTray, BenchView bench, SlotViews views, SoundPlayer sounds, ScreenShake shake, PrepFeedbackSettings settings, GearFeedback gear, GearShopFeedback gearShop)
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
            releaseEffect = new ReleaseEffect(effects, settings.Release);
            levelUpEffect = new LevelUpEffect(root.Q<Label>("levelup-label"), topBar.XpBar, topBar.UnitsChip, topBar.LevelChip, sounds, settings.LevelUp);
            Dice = new DiceFeedback(loop, effects, diceTray, shop, views, sounds, settings.Dice, topBar.Gold, gear);
            Gear = gear;
            GearShop = gearShop;

            loop.State.OnUnitJoined += HandleUnitJoined;
            loop.State.OnTrained += HandleTrained;
            loop.State.OnRankedUp += HandleRankedUp;
            loop.State.OnLeveledUp += HandleLeveledUp;
        }

        /// <summary>The juice of the Recruit dice.</summary>
        public DiceFeedback Dice { get; }

        /// <summary>The juice of gear on the party: equipping, moving, taking off, selling.</summary>
        public GearFeedback Gear { get; }

        /// <summary>The juice of the gear shop: buying, and its Reroll and Freeze buttons.</summary>
        public GearShopFeedback GearShop { get; }

        public void Dispose()
        {
            Dice.Dispose();
            if (loop.State == null)
            {
                return;
            }

            loop.State.OnUnitJoined -= HandleUnitJoined;
            loop.State.OnTrained -= HandleTrained;
            loop.State.OnRankedUp -= HandleRankedUp;
            loop.State.OnLeveledUp -= HandleLeveledUp;
        }

        /// <summary>The prep screen has just appeared: play what happened while it was hidden (a level-up or a new throw after the fight).</summary>
        public void PrepShown()
        {
            if (isLevelUpPending)
            {
                isLevelUpPending = false;
                levelUpEffect.Play();
            }

            Dice.PrepShown();
        }

        /// <summary>A unit was released: it shrinks away where it stood. In a run its hearts come back with a chime (the hearts counter swells on its own as the redraw shows the new number).</summary>
        public void Released(Slot slot, OwnedUnit unit)
        {
            sounds.Play(SoundCue.CoinSell);
            if (loop.IsRun)
            {
                sounds.Play(SoundCue.HeartGained);
            }

            UnitAsset asset = loop.Catalog.Get(unit.Entry.Id);
            releaseEffect.Play(views.RectOf(slot), asset.PortraitSprite, asset.IconTint(loop.PlayerColor));
        }

        public void Equipped(Vector2 from, Slot unit, OwnedGear piece)
        {
            Gear.Equipped(from, unit, piece);
        }

        public void Unequipped(Vector2 from, OwnedGear piece)
        {
            Gear.Unequipped(from, piece);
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

        /// <summary>Retrain switched a unit's branch: the rank-up chime, and the unit pops in its slot with particles.</summary>
        public void Retrained(Slot slot)
        {
            sounds.Play(SoundCue.RankUp);
            views.Pop(slot);
            BoonToolFeedbackSettings tools = settings.BoonTools;
            effects.Burst(views.RectOf(slot).center, tools.RetrainColor, tools.BurstCount, tools.BurstSpeed, tools.BurstSize, tools.BurstSeconds);
        }

        /// <summary>Field Forge combined two pieces: an anvil clang, sparks over the new piece, and it pops in.</summary>
        public void FieldForged(VisualElement made)
        {
            sounds.Play(SoundCue.Anvil);
            if (made == null)
            {
                return;
            }

            BoonToolFeedbackSettings tools = settings.BoonTools;
            effects.Burst(made.worldBound.center, tools.ForgeColor, tools.BurstCount, tools.BurstSpeed, tools.BurstSize, tools.BurstSeconds);
            PanelMotion.Pop(made, tools.PopSeconds, tools.PopOvershoot);
        }

        /// <summary>A Gear pair or triple opened the Gear pick: its panel pops in with a sound.</summary>
        public void GearPickOpened(VisualElement panel)
        {
            sounds.Play(SoundCue.MenuOpen);
            PanelMotion.Pop(panel, settings.Gear.PickPopupPopSeconds, settings.Gear.PickPopupOvershoot);
        }

        /// <summary>
        /// A piece of the Gear pick was picked: its card glows and swells with the pick fanfare while the other cards fade,
        /// then the popup fades as the piece flies from the card to its new Armory chip (a thud as it lands), and
        /// <paramref name="closed"/> is called. The popup puts the cards' looks back when it hides.
        /// </summary>
        public void GearPicked(VisualElement popup, VisualElement picked, IReadOnlyList<VisualElement> others, OwnedGear piece, Vector2 from, Action closed)
        {
            GearFeedbackSettings gear = settings.Gear;
            sounds.Play(SoundCue.LevelUp);
            picked.style.borderTopColor = picked.style.borderBottomColor = picked.style.borderLeftColor = picked.style.borderRightColor = gear.PickGlowColor;
            PanelMotion.Pulse(picked, gear.PickGlowSeconds, gear.PickPulseScale);
            PanelTween.Run(
                popup,
                gear.PickGlowSeconds,
                progress =>
                {
                    foreach (VisualElement other in others)
                    {
                        other.style.opacity = 1f - progress;
                    }
                },
                () =>
                {
                    Gear.FlyToArmory(piece, from, SoundCue.Thud);
                    PanelTween.Run(popup, gear.PickCloseSeconds, progress => popup.style.opacity = 1f - progress, closed);
                });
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

        /// <summary>A refused press of a button that says its own reason: a buzz, and the button shakes.</summary>
        public void Refused(VisualElement pressed)
        {
            sounds.Play(SoundCue.Error);
            PanelMotion.Shake(pressed, settings.Failure.ShakeSeconds, settings.Failure.ShakePixels);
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

        private void HandleUnitJoined(Slot slot)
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
    }
}
