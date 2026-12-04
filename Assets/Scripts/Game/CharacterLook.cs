using UnityEngine;

namespace Autobattler
{
    /// <summary>How a unit's animated character prefab is shown on the board: the prefab, its size and which way its art faces.</summary>
    public readonly struct CharacterLook
    {
        public CharacterLook(GameObject prefab, float scale, bool artFacesLeft)
        {
            Prefab = prefab;
            Scale = scale;
            ArtFacesLeft = artFacesLeft;
        }

        /// <summary>The animated character, or null for a unit drawn with its plain body sprite.</summary>
        public GameObject Prefab { get; }

        /// <summary>The prefab's size on the board, as a multiple of its own scale.</summary>
        public float Scale { get; }

        /// <summary>Whether the prefab's art looks left (the heroes' art looks right).</summary>
        public bool ArtFacesLeft { get; }
    }
}
