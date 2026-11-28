using System;
using System.Collections.Generic;

namespace Autobattler.Run
{
    /// <summary>One Recruit die: six faces, each a class. A new die has one face for each of the run's classes; a carve at a camp changes faces for good.</summary>
    public sealed class RecruitDie
    {
        private readonly UnitClass[] faces = new UnitClass[RunRules.DIE_FACES];

        internal RecruitDie(IReadOnlyList<UnitClass> faceClasses)
        {
            if (faceClasses.Count != faces.Length)
            {
                throw new ArgumentException("A die needs " + faces.Length + " faces.", nameof(faceClasses));
            }

            for (int i = 0; i < faces.Length; i++)
            {
                faces[i] = faceClasses[i];
            }
        }

        /// <summary>The class on a face (0 to 5).</summary>
        public UnitClass FaceAt(int face)
        {
            return faces[face];
        }

        internal void Carve(int face, UnitClass unitClass)
        {
            faces[face] = unitClass;
        }
    }
}
