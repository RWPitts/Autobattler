using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>What the battle screen needs to put one unit on the board before its fight: the sprite to draw, the cell it starts on, whether it starts Wounded and the looks of its attacks.</summary>
    public readonly struct UnitStart
    {
        public UnitStart(Sprite sprite, Cell cell, bool isWounded = false, UnitEffects effects = default)
        {
            Sprite = sprite;
            Cell = cell;
            IsWounded = isWounded;
            Effects = effects;
        }

        public Sprite Sprite { get; }
        public Cell Cell { get; }
        public bool IsWounded { get; }
        public UnitEffects Effects { get; }
    }
}
