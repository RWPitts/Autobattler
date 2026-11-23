using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>What the battle screen needs to put one unit on the board before its fight: the sprite to draw, the cell it starts on and whether it starts Wounded.</summary>
    public readonly struct UnitStart
    {
        public UnitStart(Sprite sprite, Cell cell, bool isWounded = false)
        {
            Sprite = sprite;
            Cell = cell;
            IsWounded = isWounded;
        }

        public Sprite Sprite { get; }
        public Cell Cell { get; }
        public bool IsWounded { get; }
    }
}
