using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The weak random dice a run starts with: each die misses a different run class and carries the other
    /// <see cref="RunRules.DIE_FACES"/> - <see cref="RunRules.DIE_BASIC_FACES"/> classes as Class faces plus
    /// <see cref="RunRules.DIE_BASIC_FACES"/> basic face (Gold, Gear or Training, at random), in a shuffled order.
    /// </summary>
    internal static class StartingDice
    {
        private static readonly FaceKind[] BASIC_FACES = { FaceKind.Gold, FaceKind.Gear, FaceKind.Training };

        /// <summary>Every face of a new tray (0 to 17, die by die), drawn from the run's seeded generator.</summary>
        public static DieFace[] Roll(IReadOnlyList<UnitClass> classes, SeededRandom random)
        {
            List<UnitClass> missing = RandomPicks.Draw(classes, RunRules.DICE_COUNT, random);
            var faces = new DieFace[DiceTray.FACE_COUNT];
            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                List<DieFace> dieFaces = DieFaces(classes, missing[die], random);
                dieFaces.CopyTo(faces, die * RunRules.DIE_FACES);
            }

            return faces;
        }

        private static List<DieFace> DieFaces(IReadOnlyList<UnitClass> classes, UnitClass missing, SeededRandom random)
        {
            var faces = new List<DieFace>();
            foreach (UnitClass unitClass in classes)
            {
                if (unitClass != missing)
                {
                    faces.Add(DieFace.Of(unitClass));
                }
            }

            for (int i = 0; i < RunRules.DIE_BASIC_FACES; i++)
            {
                faces.Add(DieFace.Of(BASIC_FACES[random.NextInt(BASIC_FACES.Length)]));
            }

            RandomPicks.Shuffle(faces, random);
            return faces;
        }
    }
}
