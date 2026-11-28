using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// A Dice run's 3 Recruit dice, the current throw (the face each die landed on and the unit it gives) and the rolls
    /// left this prep. Each roll ends with one claim or a pass; while rolls are left, the dice are thrown again at once.
    /// With no rolls left the throw is empty. Faces are numbered 0 to 17 across the tray, die by die.
    /// </summary>
    public sealed class DiceTray
    {
        private readonly DiceRoller roller;
        private readonly SeededRandom random;
        private readonly RecruitDie[] dice = new RecruitDie[RunRules.DICE_COUNT];
        private readonly CatalogEntry[] throwCards = new CatalogEntry[RunRules.DICE_COUNT];
        private readonly int[] throwFaces = new int[RunRules.DICE_COUNT];

        /// <param name="faceClasses">The class of every face, 0 to 17, die by die.</param>
        internal DiceTray(DiceRoller roller, SeededRandom random, IReadOnlyList<UnitClass> faceClasses)
        {
            if (faceClasses.Count != FACE_COUNT)
            {
                throw new ArgumentException("The tray needs " + FACE_COUNT + " faces.", nameof(faceClasses));
            }

            this.roller = roller;
            this.random = random;
            var dieFaces = new UnitClass[RunRules.DIE_FACES];
            for (int die = 0; die < dice.Length; die++)
            {
                for (int face = 0; face < dieFaces.Length; face++)
                {
                    dieFaces[face] = faceClasses[die * RunRules.DIE_FACES + face];
                }

                dice[die] = new RecruitDie(dieFaces);
            }
        }

        /// <summary>All the faces of the tray: 18.</summary>
        public const int FACE_COUNT = RunRules.DICE_COUNT * RunRules.DIE_FACES;

        public IReadOnlyList<RecruitDie> Dice => dice;

        /// <summary>The rolls left this prep; each claim or pass uses one.</summary>
        public int RollsLeft { get; private set; }

        /// <summary>The unit a die (0 to 2) shows in the current throw, or null when there is no throw.</summary>
        public CatalogEntry CardAt(int die)
        {
            return throwCards[die];
        }

        /// <summary>The face (0 to 5 on its die) a die landed on in the current throw.</summary>
        public int ThrownFaceAt(int die)
        {
            return throwFaces[die];
        }

        /// <summary>The class on a face of the tray (0 to 17).</summary>
        public UnitClass FaceClass(int face)
        {
            return dice[face / RunRules.DIE_FACES].FaceAt(face % RunRules.DIE_FACES);
        }

        /// <summary>Whether a carve can turn faces into this class: at least <see cref="RunRules.CARVE_FACES"/> faces are another class.</summary>
        public bool CanTakeCarve(UnitClass unitClass)
        {
            int others = 0;
            for (int face = 0; face < FACE_COUNT; face++)
            {
                if (FaceClass(face) != unitClass)
                {
                    others++;
                }
            }

            return others >= RunRules.CARVE_FACES;
        }

        /// <summary>Whether two faces can be carved into a class: two different faces of the tray, neither that class already.</summary>
        public bool CanCarve(UnitClass unitClass, int faceA, int faceB)
        {
            return faceA != faceB && IsCarvable(unitClass, faceA) && IsCarvable(unitClass, faceB);
        }

        /// <summary>Turns two faces into a class for good (<see cref="CanCarve"/> must hold). Any throw left this prep is thrown again with the new faces.</summary>
        internal void Carve(UnitClass unitClass, int faceA, int faceB, int partyLevel)
        {
            if (!CanCarve(unitClass, faceA, faceB))
            {
                throw new ArgumentException("Those faces cannot be carved into " + unitClass + ".");
            }

            dice[faceA / RunRules.DIE_FACES].Carve(faceA % RunRules.DIE_FACES, unitClass);
            dice[faceB / RunRules.DIE_FACES].Carve(faceB % RunRules.DIE_FACES, unitClass);
            if (RollsLeft > 0)
            {
                Throw(partyLevel);
            }
        }

        /// <summary>Gives a new prep its rolls and throws the dice when there are any.</summary>
        internal void StartRolls(int rolls, int partyLevel)
        {
            RollsLeft = rolls;
            ThrowOrClear(partyLevel);
        }

        /// <summary>Uses up one roll (a claim or a pass), then throws again while rolls are left.</summary>
        internal void UseRoll(int partyLevel)
        {
            RollsLeft--;
            ThrowOrClear(partyLevel);
        }

        /// <summary>New faces on all 3 dice; the rolls left stay the same.</summary>
        internal void Throw(int partyLevel)
        {
            for (int die = 0; die < dice.Length; die++)
            {
                (throwFaces[die], throwCards[die]) = roller.Throw(dice[die], partyLevel, random);
            }
        }

        /// <summary>Sets the throw and the rolls left straight from a save, without throwing.</summary>
        internal void Restore(CatalogEntry[] cards, int[] faces, int rollsLeft)
        {
            cards.CopyTo(throwCards, 0);
            faces.CopyTo(throwFaces, 0);
            RollsLeft = rollsLeft;
        }

        private bool IsCarvable(UnitClass unitClass, int face)
        {
            return face >= 0 && face < FACE_COUNT && FaceClass(face) != unitClass;
        }

        private void ThrowOrClear(int partyLevel)
        {
            if (RollsLeft > 0)
            {
                Throw(partyLevel);
                return;
            }

            Array.Clear(throwCards, 0, throwCards.Length);
            Array.Clear(throwFaces, 0, throwFaces.Length);
        }
    }
}
