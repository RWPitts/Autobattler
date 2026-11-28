using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// What the inspector describes: a unit at a rank, with its shape and colour, one line of note under the stats, an
    /// optional hint line, the XP bar of a unit the player owns, and whether the player may sell it from there. Owned
    /// units, shop cards, enemy units and the units of a fight all come through here, so the panel does not care where
    /// a unit came from.
    /// </summary>
    public readonly struct InspectorSubject
    {
        private InspectorSubject(UnitDefinition definition, int rank, Sprite sprite, Color tint, string note, bool isEnemy, bool canSell, string hint = null, int xp = 0, int xpToNext = 0, bool showsXp = false, bool isWounded = false, bool canHeal = false, bool canPromote = false)
        {
            Definition = definition;
            Rank = rank;
            Sprite = sprite;
            Tint = tint;
            Note = note;
            IsEnemy = isEnemy;
            CanSell = canSell;
            Hint = hint;
            Xp = xp;
            XpToNext = xpToNext;
            ShowsXp = showsXp;
            IsWounded = isWounded;
            CanHeal = canHeal;
            CanPromote = canPromote;
        }

        public UnitDefinition Definition { get; }
        public int Rank { get; }
        public Sprite Sprite { get; }
        public Color Tint { get; }

        /// <summary>The line under the stats: what it sells for, what it costs, or whose unit it is. May be empty.</summary>
        public string Note { get; }

        /// <summary>Whether the note is about an enemy (shown in a warning colour).</summary>
        public bool IsEnemy { get; }

        /// <summary>Whether the panel offers a Sell button.</summary>
        public bool CanSell { get; }

        /// <summary>Whether the unit is Wounded: the panel says it starts the next fight at half HP.</summary>
        public bool IsWounded { get; }

        /// <summary>Whether the panel offers a Heal button.</summary>
        public bool CanHeal { get; }

        /// <summary>Whether the panel offers a Promote button: the unit may pick its promotion branch now.</summary>
        public bool CanPromote { get; }

        /// <summary>A line of advice under the note, such as that the player owns this unit and can train it. Null or empty for none.</summary>
        public string Hint { get; }

        /// <summary>Whether the panel shows an XP bar (only for a unit the player owns).</summary>
        public bool ShowsXp { get; }

        /// <summary>The unit's XP toward its next rank.</summary>
        public int Xp { get; }

        /// <summary>The XP the next rank needs; 0 at the maximum rank.</summary>
        public int XpToNext { get; }

        /// <summary>
        /// One of the player's units on the bench or board: it shows its refund and XP, says when it is Wounded, can be sold when
        /// <paramref name="canSell"/> (it is the selected one) and healed when it is also Wounded and <paramref name="canHeal"/> (the selected unit of a run's prep),
        /// and promoted when it may pick its branch and <paramref name="canPromote"/> (the selected unit during prep).
        /// </summary>
        public static InspectorSubject Owned(UnitAsset asset, OwnedUnit unit, Color tint, bool canSell, bool canHeal = false, bool canPromote = false)
        {
            return new InspectorSubject(asset.ToDefinition(unit.Form), unit.Rank, asset.PortraitSprite, asset.IconTint(tint), GameText.Format("inspector.refund", unit.SellPrice), false, canSell, null, unit.Xp, unit.XpToNext, true, unit.IsWounded, canHeal && unit.IsWounded, canPromote && unit.CanPromote);
        }

        /// <summary>A shop card, as a recruit at the party level's recruit rank with its price; when the player already owns the unit, it says what training with the copy would give.</summary>
        public static InspectorSubject ShopCard(UnitAsset asset, CatalogEntry card, Color tint, bool isOwned, int partyLevel)
        {
            int rank = RunRules.RecruitRankAtPartyLevel(partyLevel);
            return new InspectorSubject(asset.ToDefinition(), rank, asset.PortraitSprite, asset.IconTint(tint), GameText.Format("inspector.shop_card", card.Price), false, false, TrainHint(asset.UnitClass, isOwned, rank));
        }

        /// <summary>A face of a Dice run's Recruit die, as a recruit at the party level's recruit rank: free to claim and worth nothing when sold; when the player already owns the unit, it says what training with the copy would give.</summary>
        public static InspectorSubject DiceFace(UnitAsset asset, Color tint, bool isOwned, int partyLevel)
        {
            int rank = RunRules.RecruitRankAtPartyLevel(partyLevel);
            return new InspectorSubject(asset.ToDefinition(), rank, asset.PortraitSprite, asset.IconTint(tint), GameText.Get("inspector.dice_face"), false, false, TrainHint(asset.UnitClass, isOwned, rank));
        }

        /// <summary>A unit a reward or the merchant offers, at its rank: it shows its price (or that it is free), and what training with it would give when the player owns the unit.</summary>
        public static InspectorSubject Offer(UnitAsset asset, UnitOffer offer, Color tint, bool isOwned)
        {
            string note = offer.Price == 0 ? GameText.Get("inspector.offer_free") : GameText.Format("inspector.offer_cost", offer.Price);
            return new InspectorSubject(asset.ToDefinition(), offer.Rank, asset.PortraitSprite, asset.IconTint(tint), note, false, false, TrainHint(asset.UnitClass, isOwned, offer.Rank));
        }

        /// <summary>An enemy unit of the next fight, read-only.</summary>
        public static InspectorSubject Enemy(UnitAsset asset, int rank, Color tint)
        {
            return new InspectorSubject(asset.ToDefinition(), rank, asset.PortraitSprite, asset.IconTint(tint), GameText.Get("inspector.enemy"), true, false);
        }

        /// <summary>A unit of the fight on screen (either team), read-only.</summary>
        public static InspectorSubject FightUnit(UnitDefinition definition, int rank, Sprite sprite, Color tint, bool isEnemy)
        {
            return new InspectorSubject(definition, rank, sprite, tint, GameText.Get(isEnemy ? "inspector.enemy" : "inspector.yours"), isEnemy, false);
        }

        /// <summary>What training an owned class-mate with a new unit at <paramref name="rank"/> would give, or null when the player owns none.</summary>
        private static string TrainHint(UnitClass unitClass, bool isOwned, int rank)
        {
            return isOwned ? GameText.Format("inspector.train_hint", RunRules.TRAIN_XP + UnitXp.ToReachRank(rank), ClassText.NameOf(unitClass)) : null;
        }
    }
}
