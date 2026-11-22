using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// What the inspector describes: a unit at a star level, with its shape and colour, one line of note under the
    /// stats, and whether the player may sell it from there. Owned units, shop cards, enemy units and the units of a
    /// fight all come through here, so the panel does not care where a unit came from.
    /// </summary>
    public readonly struct InspectorSubject
    {
        private InspectorSubject(UnitDefinition definition, int starLevel, Sprite sprite, Color tint, string note, bool isEnemy, bool canSell, int mergeStar = 0)
        {
            Definition = definition;
            StarLevel = starLevel;
            Sprite = sprite;
            Tint = tint;
            Note = note;
            IsEnemy = isEnemy;
            CanSell = canSell;
            MergeStar = mergeStar;
        }

        public UnitDefinition Definition { get; }
        public int StarLevel { get; }
        public Sprite Sprite { get; }
        public Color Tint { get; }

        /// <summary>The line under the stats: what it sells for, what it costs, or whose unit it is. May be empty.</summary>
        public string Note { get; }

        /// <summary>Whether the note is about an enemy (shown in a warning colour).</summary>
        public bool IsEnemy { get; }

        /// <summary>Whether the panel offers a Sell button.</summary>
        public bool CanSell { get; }

        /// <summary>For a shop card: the star level buying it would merge into (2 or 3), or 0 when it would not merge.</summary>
        public int MergeStar { get; }

        /// <summary>One of the player's units on the bench or board: it can be sold, and shows its refund.</summary>
        public static InspectorSubject Owned(UnitAsset asset, OwnedUnit unit, Color tint)
        {
            return new InspectorSubject(asset.ToDefinition(), unit.StarLevel, asset.BodySprite, tint, GameText.Format("inspector.refund", unit.GoldSpent), false, true);
        }

        /// <summary>A shop card, as a 1-star unit with its price and the star level buying it would merge into (0 for none).</summary>
        public static InspectorSubject ShopCard(UnitAsset asset, CatalogEntry card, Color tint, int mergeStar)
        {
            return new InspectorSubject(asset.ToDefinition(), 1, asset.BodySprite, tint, GameText.Format("inspector.shop_card", card.Price), false, false, mergeStar);
        }

        /// <summary>An enemy unit of the next fight, read-only.</summary>
        public static InspectorSubject Enemy(UnitAsset asset, int starLevel, Color tint)
        {
            return new InspectorSubject(asset.ToDefinition(), starLevel, asset.BodySprite, tint, GameText.Get("inspector.enemy"), true, false);
        }

        /// <summary>A unit of the fight on screen (either team), read-only.</summary>
        public static InspectorSubject FightUnit(UnitDefinition definition, int starLevel, Sprite sprite, Color tint, bool isEnemy)
        {
            return new InspectorSubject(definition, starLevel, sprite, tint, GameText.Get(isEnemy ? "inspector.enemy" : "inspector.yours"), isEnemy, false);
        }
    }
}
