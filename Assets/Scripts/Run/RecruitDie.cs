using System;
using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>
    /// One Recruit die: six faces. A new die has class faces and one basic face; a spare face placed on it, or the
    /// blacksmith's Gild, changes a face for good.
    /// </summary>
    public sealed class RecruitDie
    {
        private readonly DieFace[] faces = new DieFace[RunRules.DIE_FACES];

        internal RecruitDie(IReadOnlyList<DieFace> dieFaces)
        {
            if (dieFaces.Count != faces.Length)
            {
                throw new ArgumentException("A die needs " + faces.Length + " faces.", nameof(dieFaces));
            }

            for (int i = 0; i < faces.Length; i++)
            {
                faces[i] = dieFaces[i];
            }
        }

        /// <summary>A face (0 to 5).</summary>
        public DieFace FaceAt(int face)
        {
            return faces[face];
        }

        /// <summary>How many of the die's faces are Gold or Gear (at most <see cref="RunRules.GOLD_GEAR_FACES_PER_DIE"/>).</summary>
        public int GoldOrGearCount()
        {
            int count = 0;
            foreach (DieFace face in faces)
            {
                count += face.IsGoldOrGear ? 1 : 0;
            }

            return count;
        }

        internal void SetFace(int face, DieFace dieFace)
        {
            faces[face] = dieFace;
        }
    }
}
