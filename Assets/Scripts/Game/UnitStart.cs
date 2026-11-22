using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>What the battle screen needs to put one unit on the board before its fight: the sprite to draw and the cell it starts on.</summary>
    public readonly struct UnitStart
    {
        public UnitStart(Sprite sprite, Cell cell)
        {
            Sprite = sprite;
            Cell = cell;
        }

        public Sprite Sprite { get; }
        public Cell Cell { get; }
    }
}
