using System;
using System.Collections.Generic;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// The gear pieces: the stat pieces, one stat each, with their normal and Masterwork amounts, and the ability pieces,
    /// one trigger and one effect each. A piece is looked up by its id, which is its name text key.
    /// </summary>
    [CreateAssetMenu(fileName = "GearCatalog", menuName = "Autobattler/Gear Catalog")]
    public sealed class GearCatalogAsset : ScriptableObject
    {
        /// <summary>One normal gear piece and how much its stat rises, normal and Masterwork.</summary>
        [Serializable]
        public sealed class Entry
        {
            [SerializeField, Tooltip("The text key of the piece's name in Text.csv; also the piece's id.")]
            private string nameKey;

            [SerializeField, Tooltip("The stat the piece raises. Percent: AttackDamage, AttackSpeed, MaxHp, MovePower, Lifesteal. Flat: Armor, MagicResist, StartingMana (of a 100 mana bar). CritSooner: attacks sooner.")]
            private GearStat stat;

            [SerializeField, Tooltip("The piece's picture on gear cards, chips and slots (a Masterwork piece shares it, framed in gold).")]
            private Sprite picture;

            [SerializeField, Min(0), Tooltip("How much the normal piece raises its stat (percent or flat, see Stat).")]
            private int amount;

            [SerializeField, Min(0), Tooltip("How much the Masterwork piece raises its stat (percent or flat, see Stat); higher than the normal amount.")]
            private int masterworkAmount;

            public string NameKey => nameKey;
            public GearStat Stat => stat;
            public int Amount => amount;
            public int MasterworkAmount => masterworkAmount;
            public Sprite Picture => picture;
        }

        /// <summary>One ability piece: when it fires and what it does.</summary>
        [Serializable]
        public sealed class AbilityEntry
        {
            [SerializeField, Tooltip("The text key of the piece's name in Text.csv; also the piece's id.")]
            private string nameKey;

            [SerializeField, Tooltip("The piece's picture on gear cards, chips and slots.")]
            private Sprite picture;

            [SerializeField, Tooltip("When the piece fires. After firing it waits 2 seconds before it can fire again, or 5 seconds when its wearer's passive acting set it off.")]
            private GearTrigger trigger;

            [SerializeField, Tooltip("What the piece does when it fires; it never changes the wearer's move.")]
            private GearEffect effect;

            [SerializeField, Min(0), Tooltip("DrainTargetMana, NearestAllyGainsMana: the mana (flat). ShieldSelf, ShieldAndManaSelf: the shield at rank 1. ArcFromTarget: the arc's magic damage at rank 1. BurnAdjacentEnemies: the burn's magic damage per pulse at rank 1. Rank 1 amounts scale with the wearer's rank. SplashNearTarget: the percent of the crit's damage the splash deals (not scaled by rank). Unused by the other effects.")]
            private int amount;

            [SerializeField, Min(0), Tooltip("ShieldAndManaSelf only: the mana the wearer gains (flat).")]
            private int mana;

            [SerializeField, Min(0), Tooltip("HexTarget, WitherTarget, HasteLane: how many ticks the hex, wither or haste lasts (20 ticks a second). Unused by the other effects.")]
            private int ticks;

            public string NameKey => nameKey;
            public GearTrigger Trigger => trigger;
            public GearEffect Effect => effect;
            public int Amount => amount;
            public int Mana => mana;
            public int Ticks => ticks;
            public Sprite Picture => picture;
        }

        [SerializeField, Tooltip("Every stat piece, one stat each.")]
        private List<Entry> entries = new List<Entry>();

        [SerializeField, Tooltip("Every ability piece, one trigger and one effect each.")]
        private List<AbilityEntry> abilityPieces = new List<AbilityEntry>();

        public IReadOnlyList<Entry> Entries => entries;
        public IReadOnlyList<AbilityEntry> AbilityPieces => abilityPieces;

        /// <summary>The stat piece entry with this id.</summary>
        /// <exception cref="KeyNotFoundException">No entry has this id.</exception>
        public Entry Get(string id)
        {
            foreach (Entry entry in entries)
            {
                if (entry.NameKey == id)
                {
                    return entry;
                }
            }

            throw new KeyNotFoundException("The gear catalog " + name + " has no piece with the id " + id + ".");
        }

        /// <summary>The picture of the stat or ability piece with this id, or null when no piece has it.</summary>
        public Sprite PictureOf(string id)
        {
            foreach (AbilityEntry ability in abilityPieces)
            {
                if (ability.NameKey == id)
                {
                    return ability.Picture;
                }
            }

            foreach (Entry entry in entries)
            {
                if (entry.NameKey == id)
                {
                    return entry.Picture;
                }
            }

            return null;
        }

        /// <summary>
        /// The fight's version of the piece with this id: a Normal or a Masterwork stat piece with its one buff, or an
        /// ability piece with its trigger and effect (ability pieces have no Masterwork version, so <paramref name="masterwork"/>
        /// is ignored for them).
        /// </summary>
        /// <exception cref="KeyNotFoundException">No entry has this id.</exception>
        public GearPiece ToPiece(string id, bool masterwork)
        {
            foreach (AbilityEntry ability in abilityPieces)
            {
                if (ability.NameKey == id)
                {
                    return new GearPiece(id, new GearAbility(ability.Trigger, ability.Effect, ability.Amount, ability.Mana, ability.Ticks));
                }
            }

            Entry entry = Get(id);
            int amount = masterwork ? entry.MasterworkAmount : entry.Amount;
            return new GearPiece(id, masterwork ? GearKind.Masterwork : GearKind.Normal, new GearBuff(entry.Stat, amount));
        }
    }
}
