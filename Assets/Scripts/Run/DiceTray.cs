using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The run's 3 Recruit dice, the current throw (the face each die landed on and the unit it gives), the dice held
    /// for a rethrow and the rolls left this prep. Each roll ends with one claim or a pass; while rolls are left, the
    /// dice are thrown again at once. With no rolls left the throw is empty. Faces are numbered 0 to 17 across the tray,
    /// die by die. Dice whose thrown faces share a class make a pair or a triple; a triple shows every die's unit one
    /// tier higher.
    /// </summary>
    public sealed class DiceTray
    {
        private readonly DiceRoller roller;
        private readonly SeededRandom random;
        private readonly RecruitDie[] dice = new RecruitDie[RunRules.DICE_COUNT];
        private readonly CatalogEntry[] throwCards = new CatalogEntry[RunRules.DICE_COUNT];
        private readonly CatalogEntry[] baseCards = new CatalogEntry[RunRules.DICE_COUNT];
        private readonly int[] throwFaces = new int[RunRules.DICE_COUNT];
        private readonly bool[] locks = new bool[RunRules.DICE_COUNT];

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

        /// <summary>Whether all 3 dice of the current throw show units of one class.</summary>
        public bool IsTriple => ComboAt(0) == DiceCombo.Triple;

        /// <summary>The unit a die (0 to 2) shows in the current throw, or null when there is no throw.</summary>
        public CatalogEntry CardAt(int die)
        {
            return throwCards[die];
        }

        /// <summary>The unit a die (0 to 2) showed before a triple raised it a tier; the same as <see cref="CardAt"/> without a triple.</summary>
        public CatalogEntry BaseCardAt(int die)
        {
            return baseCards[die];
        }

        /// <summary>
        /// Whether a die (0 to 2) has a face that would make a combo with the dice as they lie: the class of a held die,
        /// or the class both other dice showed when they match.
        /// </summary>
        public bool CanComplete(int die)
        {
            for (int face = 0; face < RunRules.DIE_FACES; face++)
            {
                if (Completes(die, dice[die].FaceAt(face)))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The face (0 to 5 on its die) a die landed on in the current throw.</summary>
        public int ThrownFaceAt(int die)
        {
            return throwFaces[die];
        }

        /// <summary>Whether a die is held: a rethrow leaves its face and unit as they are.</summary>
        public bool IsLocked(int die)
        {
            return locks[die];
        }

        /// <summary>Whether a die could be held now (see <see cref="LockCheck"/>).</summary>
        public bool CanLock(int die)
        {
            return LockCheck(die) == PrepResult.Ok;
        }

        /// <summary>
        /// Why a die (0 to 2) can't be held now, or Ok. It needs rolls left, a unit on it and no triple showing, and at
        /// least one die must stay free to be thrown.
        /// </summary>
        public PrepResult LockCheck(int die)
        {
            if (RollsLeft == 0 || throwCards[die] == null || IsTriple)
            {
                return PrepResult.CannotLock;
            }

            return LockedCount() + (locks[die] ? 0 : 1) < RunRules.DICE_COUNT ? PrepResult.Ok : PrepResult.LastUnlockedDie;
        }

        /// <summary>What a die (0 to 2) makes with the other dice of the throw; None for a die without a unit.</summary>
        public DiceCombo ComboAt(int die)
        {
            if (throwCards[die] == null)
            {
                return DiceCombo.None;
            }

            int matches = 0;
            for (int other = 0; other < RunRules.DICE_COUNT; other++)
            {
                if (throwCards[other] != null && ThrownClass(other) == ThrownClass(die))
                {
                    matches++;
                }
            }

            return matches == RunRules.DICE_COUNT ? DiceCombo.Triple : matches == 2 ? DiceCombo.Pair : DiceCombo.None;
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

        /// <summary>Turns two faces into a class for good (<see cref="CanCarve"/> must hold). Any throw left this prep is thrown again, all 3 dice, with the new faces.</summary>
        internal void Carve(UnitClass unitClass, int faceA, int faceB, int partyLevel)
        {
            if (!CanCarve(unitClass, faceA, faceB))
            {
                throw new ArgumentException("Those faces cannot be carved into " + unitClass + ".");
            }

            dice[faceA / RunRules.DIE_FACES].Carve(faceA % RunRules.DIE_FACES, unitClass);
            dice[faceB / RunRules.DIE_FACES].Carve(faceB % RunRules.DIE_FACES, unitClass);
            ThrowOrClear(partyLevel);
        }

        /// <summary>
        /// Whether one face on each die can be carved into a class (Banner-Bearer): <see cref="RunRules.BANNER_CARVE_FACES"/>
        /// tray faces (0 to 17), the n-th on die n, none of them that class already.
        /// </summary>
        public bool CanCarveOnEachDie(UnitClass unitClass, IReadOnlyList<int> faces)
        {
            if (faces == null || faces.Count != RunRules.BANNER_CARVE_FACES)
            {
                return false;
            }

            for (int die = 0; die < faces.Count; die++)
            {
                if (!IsCarvable(unitClass, faces[die]) || faces[die] / RunRules.DIE_FACES != die)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Whether every die still has a face of another class, so one face on each can be carved into this class.</summary>
        public bool CanTakeCarveOnEachDie(UnitClass unitClass)
        {
            foreach (RecruitDie die in dice)
            {
                bool hasOther = false;
                for (int face = 0; face < RunRules.DIE_FACES; face++)
                {
                    hasOther |= die.FaceAt(face) != unitClass;
                }

                if (!hasOther)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Turns one face on each die into a class for good (<see cref="CanCarveOnEachDie"/> must hold). Any throw left this prep is thrown again, all 3 dice, with the new faces.</summary>
        internal void CarveOnEachDie(UnitClass unitClass, IReadOnlyList<int> faces, int partyLevel)
        {
            if (!CanCarveOnEachDie(unitClass, faces))
            {
                throw new ArgumentException("Those faces cannot be carved into " + unitClass + ".");
            }

            foreach (int face in faces)
            {
                dice[face / RunRules.DIE_FACES].Carve(face % RunRules.DIE_FACES, unitClass);
            }

            ThrowOrClear(partyLevel);
        }

        /// <summary>Gives a new prep its rolls and throws the dice when there are any.</summary>
        internal void StartRolls(int rolls, int partyLevel)
        {
            RollsLeft = rolls;
            ThrowOrClear(partyLevel);
        }

        /// <summary>Uses up one roll (a claim or a pass), then throws all 3 dice again while rolls are left.</summary>
        internal void UseRoll(int partyLevel)
        {
            RollsLeft--;
            ThrowOrClear(partyLevel);
        }

        /// <summary>Lets go of every held die and throws all 3 again; the rolls left stay the same (a triple's claim).</summary>
        internal void ThrowAll(int partyLevel)
        {
            Array.Clear(locks, 0, locks.Length);
            Throw(partyLevel);
        }

        /// <summary>Holds a free die or lets go of a held one (<see cref="LockCheck"/> must allow holding).</summary>
        internal void ToggleLock(int die)
        {
            locks[die] = !locks[die];
        }

        /// <summary>
        /// New faces on the dice that are not held, then their units; the rolls left stay the same. A throw that comes out
        /// a triple shows every die's unit one tier higher, and lets go of the held dice.
        /// </summary>
        internal void Throw(int partyLevel)
        {
            for (int die = 0; die < dice.Length; die++)
            {
                if (!locks[die])
                {
                    throwFaces[die] = roller.RollFace(random);
                }
            }

            for (int die = 0; die < dice.Length; die++)
            {
                if (!locks[die])
                {
                    throwCards[die] = roller.RollUnit(ThrownClass(die), partyLevel, random);
                }
            }

            throwCards.CopyTo(baseCards, 0);
            if (IsTriple)
            {
                UpgradeTriple();
            }
        }

        /// <summary>Sets the throw and the rolls left straight from a save, without throwing; no die is held.</summary>
        internal void Restore(CatalogEntry[] cards, int[] faces, int rollsLeft)
        {
            cards.CopyTo(throwCards, 0);
            cards.CopyTo(baseCards, 0);
            faces.CopyTo(throwFaces, 0);
            RollsLeft = rollsLeft;
            Array.Clear(locks, 0, locks.Length);
        }

        private UnitClass ThrownClass(int die)
        {
            return dice[die].FaceAt(throwFaces[die]);
        }

        private bool Completes(int die, UnitClass unitClass)
        {
            int first = (die + 1) % RunRules.DICE_COUNT;
            int second = (die + 2) % RunRules.DICE_COUNT;
            if (throwCards[first] != null && throwCards[second] != null && ThrownClass(first) == unitClass && ThrownClass(second) == unitClass)
            {
                return true;
            }

            for (int other = 0; other < RunRules.DICE_COUNT; other++)
            {
                if (other != die && locks[other] && ThrownClass(other) == unitClass)
                {
                    return true;
                }
            }

            return false;
        }

        private int LockedCount()
        {
            int locked = 0;
            foreach (bool isLocked in locks)
            {
                locked += isLocked ? 1 : 0;
            }

            return locked;
        }

        private void UpgradeTriple()
        {
            Array.Clear(locks, 0, locks.Length);
            for (int die = 0; die < dice.Length; die++)
            {
                int tier = Math.Min(throwCards[die].Tier + RunRules.DICE_TRIPLE_TIER_BONUS, RunRules.TIERS);
                throwCards[die] = roller.DrawAtTier(ThrownClass(die), tier, random);
            }
        }

        private bool IsCarvable(UnitClass unitClass, int face)
        {
            return face >= 0 && face < FACE_COUNT && FaceClass(face) != unitClass;
        }

        private void ThrowOrClear(int partyLevel)
        {
            if (RollsLeft > 0)
            {
                ThrowAll(partyLevel);
                return;
            }

            Array.Clear(locks, 0, locks.Length);
            Array.Clear(throwCards, 0, throwCards.Length);
            Array.Clear(baseCards, 0, baseCards.Length);
            Array.Clear(throwFaces, 0, throwFaces.Length);
        }
    }
}
