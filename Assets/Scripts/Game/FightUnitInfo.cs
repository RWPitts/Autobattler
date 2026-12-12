using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>A unit of the fight on screen, as the inspector needs it: its stats, star level, shape, colour and side.</summary>
    public readonly struct FightUnitInfo
    {
        public FightUnitInfo(UnitDefinition definition, int rank, Sprite sprite, Color color, bool isEnemy, bool isGrown)
        {
            IsGrown = isGrown;
            Definition = definition;
            Rank = rank;
            Sprite = sprite;
            Color = color;
            IsEnemy = isEnemy;
        }

        public UnitDefinition Definition { get; }
        public int Rank { get; }
        public Sprite Sprite { get; }
        public Color Color { get; }

        /// <summary>True for a unit of team B, the enemy.</summary>
        public bool IsEnemy { get; }

        /// <summary>True for a unit grown in the fight (a treant, a thornbush).</summary>
        public bool IsGrown { get; }
    }
}
