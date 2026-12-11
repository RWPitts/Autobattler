using System;
using System.Collections.Generic;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestSupport;

namespace Autobattler.Run.Tests
{
    /// <summary>Preps whose dice carry special faces, for the special face tests.</summary>
    internal static class FaceTestSupport
    {
        public const int SEED = 3;

        /// <summary>The run classes of a prep made with <see cref="SEED"/>.</summary>
        public static IReadOnlyList<UnitClass> Classes { get; } = new PrepState(TieredCatalog(), SEED).Classes;

        /// <summary>A Class face of the seed's n-th run class (0 to 5).</summary>
        public static DieFace ClassFace(int rotationIndex)
        {
            return DieFace.Of(Classes[rotationIndex]);
        }

        public static DieFace Face(FaceKind kind, int rotationIndex = 0)
        {
            return DieFace.Of(kind, Classes[rotationIndex]);
        }

        /// <summary>
        /// A first prep (7 rolls, Act 1, test gear) whose dice show the given faces, die by die, with every Class, Gilded and
        /// Wild die at its lowest tier, thrown (free) until they do. A die gets its face on all 6 faces, except Gold and Gear, which the limit keeps to
        /// <see cref="RunRules.GOLD_GEAR_FACES_PER_DIE"/> faces with Echo faces on the rest.
        /// </summary>
        public static PrepState PrepWithDice(DieFace die0, DieFace die1, DieFace die2)
        {
            var wanted = new[] { die0, die1, die2 };
            var faces = new DieFace[DiceTray.FACE_COUNT];
            for (int face = 0; face < faces.Length; face++)
            {
                DieFace dieFace = wanted[face / RunRules.DIE_FACES];
                bool overLimit = dieFace.IsGoldOrGear && face % RunRules.DIE_FACES >= RunRules.GOLD_GEAR_FACES_PER_DIE;
                faces[face] = overLimit ? DieFace.Of(FaceKind.Echo) : dieFace;
            }

            PrepState prep = PrepWithFaces(faces);
            for (int attempt = 0; attempt < 1000 && !Landed(prep, wanted); attempt++)
            {
                prep.Dice.Throw(prep.Act);
            }

            Assert.That(Landed(prep, wanted), Is.True, "the dice never showed the wanted faces");
            return prep;
        }

        private static bool Landed(PrepState prep, DieFace[] wanted)
        {
            for (int die = 0; die < wanted.Length; die++)
            {
                if (!prep.Dice.ThrownFace(die).Equals(wanted[die]) || !AtLowestTier(prep, die))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Whether a Class, Gilded or Wild die rolled tier 1 (Act 1 also rolls tier 2); other dice always pass.</summary>
        private static bool AtLowestTier(PrepState prep, int die)
        {
            FaceKind kind = prep.Dice.ThrownFace(die).Kind;
            CatalogEntry card = prep.Dice.BaseCardAt(die);
            if (card == null || (kind != FaceKind.Class && kind != FaceKind.Gilded && kind != FaceKind.Wild))
            {
                return true;
            }

            int lowest = kind == FaceKind.Gilded ? Math.Min(1 + RunRules.GILDED_TIER_BONUS, RunRules.TIERS) : 1;
            return card.Tier == lowest;
        }

        /// <summary>18 Class faces: face n of each die the seed's n-th run class.</summary>
        public static DieFace[] EveryClassFaces()
        {
            var faces = new DieFace[DiceTray.FACE_COUNT];
            for (int face = 0; face < faces.Length; face++)
            {
                faces[face] = ClassFace(face % RunRules.DIE_FACES);
            }

            return faces;
        }

        /// <summary>A first prep (7 rolls, Act 1, test gear) with these 18 tray faces. Freshly thrown.</summary>
        public static PrepState PrepWithFaces(DieFace[] faces)
        {
            PrepSaveData data = new PrepState(TieredCatalog(), SEED, RICH, RunTestContent.Gear()).Save();
            for (int face = 0; face < DiceTray.FACE_COUNT; face++)
            {
                data.diceFaces[face] = (int)faces[face].Class;
                data.diceFaceKinds[face] = (int)faces[face].Kind;
            }

            data.throwCards = new[] { string.Empty, string.Empty, string.Empty };
            data.throwFaces = new int[RunRules.DICE_COUNT];
            data.throwClasses = new int[RunRules.DICE_COUNT];
            PrepState prep = PrepState.Restore(TieredCatalog(), data, RunTestContent.Gear());
            prep.Dice.Throw(prep.Act);
            return prep;
        }

        /// <summary>
        /// The tray of a saved prep as dice were before the random starting dice: every face a Class face, face n of each
        /// die the run's n-th class. The saved throw is cleared, since it may not fit the new faces.
        /// </summary>
        public static void PutEveryClassOnEveryDie(PrepSaveData data)
        {
            for (int face = 0; face < DiceTray.FACE_COUNT; face++)
            {
                data.diceFaces[face] = data.classes[face % RunRules.DIE_FACES];
                data.diceFaceKinds[face] = (int)FaceKind.Class;
            }

            data.throwCards = new[] { string.Empty, string.Empty, string.Empty };
            data.throwFaces = new int[RunRules.DICE_COUNT];
            data.throwClasses = new int[RunRules.DICE_COUNT];
        }

        /// <summary>The run reloaded with <see cref="PutEveryClassOnEveryDie"/>'s tray, thrown again when it has rolls left.</summary>
        public static RunState WithEveryClassOnEveryDie(RunState run, RunContent content)
        {
            RunSaveData data = run.Save();
            PutEveryClassOnEveryDie(data.prep);
            RunState loaded = RunState.Load(content, data);
            if (loaded.Prep.Dice.RollsLeft > 0)
            {
                loaded.Prep.Dice.Throw(loaded.Prep.Act);
            }

            return loaded;
        }

        /// <summary>Puts a face on a tray face for good, the way the map does: through the spare faces (the replaced face stays there).</summary>
        public static void SetFace(DiceTray dice, int face, DieFace dieFace, int act)
        {
            dice.AddSpare(dieFace);
            dice.PlaceSpare(dice.SpareFaces.Count - 1, face, act);
        }

        /// <summary>Puts Gold faces on the first faces of every die that are not Gold or Gear yet, until each die holds 2 Gold and Gear faces, so no die has room for more.</summary>
        public static void FillGoldLimit(DiceTray dice, int act)
        {
            for (int die = 0; die < RunRules.DICE_COUNT; die++)
            {
                for (int face = die * RunRules.DIE_FACES; dice.Dice[die].GoldOrGearCount() < RunRules.GOLD_GEAR_FACES_PER_DIE; face++)
                {
                    if (!dice.FaceOf(face).IsGoldOrGear)
                    {
                        SetFace(dice, face, DieFace.Of(FaceKind.Gold), act);
                    }
                }
            }
        }
    }
}
