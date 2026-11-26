using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>What the battle screen needs to put one unit on the board before its fight.</summary>
    public readonly struct UnitStart
    {
        public UnitStart(Sprite sprite, Cell cell, bool isWounded = false, UnitEffects effects = default, UnitAsset summons = null, GameObject characterPrefab = null, bool facesLeft = false, Sprite portraitSprite = null)
        {
            Sprite = sprite;
            Cell = cell;
            IsWounded = isWounded;
            Effects = effects;
            Summons = summons;
            CharacterPrefab = characterPrefab;
            FacesLeft = facesLeft;
            PortraitSprite = portraitSprite != null ? portraitSprite : sprite;
        }

        public Sprite Sprite { get; }
        public Cell Cell { get; }
        public bool IsWounded { get; }
        public UnitEffects Effects { get; }

        /// <summary>The battle-only unit this unit can grow during the fight (a treant), which the screen needs a look for; null for most units.</summary>
        public UnitAsset Summons { get; }
        public GameObject CharacterPrefab { get; }
        public bool FacesLeft { get; }
        public Sprite PortraitSprite { get; }
    }
}
