using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The run's 3 Recruit dice, the current throw (the face each die landed on and what it gives), the dice held for a
    /// rethrow and the rolls left this prep. Each roll ends with one claim or a pass; while rolls are left, the dice are
    /// thrown again at once. With no rolls left the throw is empty. Faces are numbered 0 to 17 across the tray, die by
    /// die. Dice that match make a pair or a triple: unit dice (Class, Gilded and Wild faces) match by class, Gold, Gear,
    /// Training and Echo faces only their own kind (Big Training counts as Training). A triple shows every unit die's unit one tier higher (an Echo's stays).
    /// </summary>
    public sealed class DiceTray
    {
        private readonly DiceRoller roller;
        private readonly SeededRandom random;
        private readonly Func<IReadOnlyList<CatalogEntry>> ownedUnits;
        private readonly RecruitDie[] dice = new RecruitDie[RunRules.DICE_COUNT];
        private readonly CatalogEntry[] throwCards = new CatalogEntry[RunRules.DICE_COUNT];
        private readonly CatalogEntry[] baseCards = new CatalogEntry[RunRules.DICE_COUNT];
        private readonly UnitClass[] throwClasses = new UnitClass[RunRules.DICE_COUNT];
        private readonly int[] throwFaces = new int[RunRules.DICE_COUNT];
        private readonly bool[] locks = new bool[RunRules.DICE_COUNT];

        /// <param name="faces">Every face, 0 to 17, die by die.</param>
        /// <param name="ownedUnits">The unit type of every unit the player owns (board and bench), for Echo faces.</param>
        internal DiceTray(DiceRoller roller, SeededRandom random, IReadOnlyList<DieFace> faces, Func<IReadOnlyList<CatalogEntry>> ownedUnits)
        {
            if (faces.Count != FACE_COUNT)
            {
                throw new ArgumentException("The tray needs " + FACE_COUNT + " faces.", nameof(faces));
            }

            this.roller = roller;
            this.random = random;
            this.ownedUnits = ownedUnits;
            var dieFaces = new DieFace[RunRules.DIE_FACES];
            for (int die = 0; die < dice.Length; die++)
            {
                for (int face = 0; face < dieFaces.Length; face++)
                {
                    dieFaces[face] = faces[die * RunRules.DIE_FACES + face];
                }

                dice[die] = new RecruitDie(dieFaces);
            }
        }

        /// <summary>All the faces of the tray: 18.</summary>
        public const int FACE_COUNT = RunRules.DICE_COUNT * RunRules.DIE_FACES;

        public IReadOnlyList<RecruitDie> Dice => dice;

        /// <summary>The rolls left this prep; each claim or pass uses one.</summary>
        public int RollsLeft { get; private set; }

        /// <summary>Whether all 3 dice of the current throw match.</summary>
        public bool IsTriple => ComboAt(0) == DiceCombo.Triple;

        /// <summary>The unit a die (0 to 2) shows in the current throw, or null when there is no throw or the die shows Gold, Gear or Training.</summary>
        public CatalogEntry CardAt(int die)
        {
            return throwCards[die];
        }

        /// <summary>The unit a die (0 to 2) showed before a triple raised it a tier; the same as <see cref="CardAt"/> without a triple.</summary>
        public CatalogEntry BaseCardAt(int die)
        {
            return baseCards[die];
        }

        /// <summary>Whether a die (0 to 2) shows something to claim in the current throw: a unit, or a Gold, Gear or Training face.</summary>
        public bool Shows(int die)
        {
            return RollsLeft > 0 && (throwCards[die] != null || !ThrownFace(die).ShowsUnit);
        }

        /// <summary>The face a die (0 to 2) landed on in the current throw.</summary>
        public DieFace ThrownFace(int die)
        {
            return dice[die].FaceAt(throwFaces[die]);
        }

        /// <summary>The class a unit die (Class, Gilded or Wild face) shows in the current throw: a Wild's is the class it took when it landed.</summary>
        public UnitClass ThrownClassAt(int die)
        {
            return throwClasses[die];
        }

        /// <summary>
        /// Whether a die (0 to 2) has a face that would make a combo with the dice as they lie: a face matching a held
        /// die, or matching both other dice when they match each other.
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

        /// <summary>Whether a die is held: a rethrow leaves its face and what it shows as they are.</summary>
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
        /// Why a die (0 to 2) can't be held now, or Ok. It needs rolls left, something shown on it and no triple showing,
        /// and at least one die must stay free to be thrown.
        /// </summary>
        public PrepResult LockCheck(int die)
        {
            if (RollsLeft == 0 || !Shows(die) || IsTriple)
            {
                return PrepResult.CannotLock;
            }

            return LockedCount() + (locks[die] ? 0 : 1) < RunRules.DICE_COUNT ? PrepResult.Ok : PrepResult.LastUnlockedDie;
        }

        /// <summary>What a die (0 to 2) makes with the other dice of the throw; None for a die that shows nothing.</summary>
        public DiceCombo ComboAt(int die)
        {
            if (!Shows(die))
            {
                return DiceCombo.None;
            }

            int matches = 0;
            for (int other = 0; other < RunRules.DICE_COUNT; other++)
            {
                if (Shows(other) && Matches(other, die))
                {
                    matches++;
                }
            }

            return matches == RunRules.DICE_COUNT ? DiceCombo.Triple : matches == 2 ? DiceCombo.Pair : DiceCombo.None;
        }

        /// <summary>A face of the tray (0 to 17).</summary>
        public DieFace FaceOf(int face)
        {
            return dice[face / RunRules.DIE_FACES].FaceAt(face % RunRules.DIE_FACES);
        }

        /// <summary>The class on a face of the tray (0 to 17); meaningful only for a Class or Gilded face (see <see cref="FaceOf"/>).</summary>
        public UnitClass FaceClass(int face)
        {
            return FaceOf(face).Class;
        }

        /// <summary>
        /// Whether a special face of a kind can go on a tray face (0 to 17), replacing it: any face may be replaced, a
        /// Gilded face only goes on a Class face (and keeps its class), and a die never holds more than
        /// <see cref="RunRules.GOLD_GEAR_FACES_PER_DIE"/> Gold and Gear faces together.
        /// </summary>
        public bool CanPlace(FaceKind kind, int face)
        {
            if (face < 0 || face >= FACE_COUNT || kind == FaceKind.Class)
            {
                return false;
            }

            DieFace replaced = FaceOf(face);
            if (kind == FaceKind.Gilded)
            {
                return replaced.Kind == FaceKind.Class;
            }

            if (kind != FaceKind.Gold && kind != FaceKind.Gear)
            {
                return true;
            }

            int goldOrGear = dice[face / RunRules.DIE_FACES].GoldOrGearCount() - (replaced.IsGoldOrGear ? 1 : 0);
            return goldOrGear < RunRules.GOLD_GEAR_FACES_PER_DIE;
        }

        /// <summary>
        /// Whether the tray has room for a new face of a kind, so a source may offer it: for Gold and Gear a die below its
        /// limit of <see cref="RunRules.GOLD_GEAR_FACES_PER_DIE"/>, for Gilded a Class face; the other kinds always fit.
        /// </summary>
        public bool HasRoomFor(FaceKind kind)
        {
            if (kind == FaceKind.Gold || kind == FaceKind.Gear)
            {
                foreach (RecruitDie die in dice)
                {
                    if (die.GoldOrGearCount() < RunRules.GOLD_GEAR_FACES_PER_DIE)
                    {
                        return true;
                    }
                }

                return false;
            }

            for (int face = 0; face < FACE_COUNT; face++)
            {
                if (CanPlace(kind, face))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Puts a special face on a tray face for good (<see cref="CanPlace"/> must hold). Any throw left this prep is thrown again, all 3 dice, with the new faces.</summary>
        internal void Place(FaceKind kind, int face, int act)
        {
            if (!CanPlace(kind, face))
            {
                throw new ArgumentException("A " + kind + " face cannot go on face " + face + ".");
            }

            SetFace(face, DieFace.Of(kind, FaceClass(face)));
            ThrowOrClear(act);
        }

        /// <summary>Whether a carve can turn faces into this class: at least <see cref="RunRules.CARVE_FACES"/> faces are not that class.</summary>
        public bool CanTakeCarve(UnitClass unitClass)
        {
            int others = 0;
            for (int face = 0; face < FACE_COUNT; face++)
            {
                if (IsCarvable(unitClass, face))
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

        /// <summary>Turns two faces into Class faces of a class for good (<see cref="CanCarve"/> must hold). Any throw left this prep is thrown again, all 3 dice, with the new faces.</summary>
        internal void Carve(UnitClass unitClass, int faceA, int faceB, int act)
        {
            if (!CanCarve(unitClass, faceA, faceB))
            {
                throw new ArgumentException("Those faces cannot be carved into " + unitClass + ".");
            }

            SetFace(faceA, DieFace.Of(unitClass));
            SetFace(faceB, DieFace.Of(unitClass));
            ThrowOrClear(act);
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

        /// <summary>Whether every die still has a face that is not this class, so one face on each can be carved into it.</summary>
        public bool CanTakeCarveOnEachDie(UnitClass unitClass)
        {
            for (int die = 0; die < dice.Length; die++)
            {
                bool hasOther = false;
                for (int face = 0; face < RunRules.DIE_FACES; face++)
                {
                    hasOther |= IsCarvable(unitClass, die * RunRules.DIE_FACES + face);
                }

                if (!hasOther)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Turns one face on each die into a Class face of a class for good (<see cref="CanCarveOnEachDie"/> must hold). Any throw left this prep is thrown again, all 3 dice, with the new faces.</summary>
        internal void CarveOnEachDie(UnitClass unitClass, IReadOnlyList<int> faces, int act)
        {
            if (!CanCarveOnEachDie(unitClass, faces))
            {
                throw new ArgumentException("Those faces cannot be carved into " + unitClass + ".");
            }

            foreach (int face in faces)
            {
                SetFace(face, DieFace.Of(unitClass));
            }

            ThrowOrClear(act);
        }

        /// <summary>Whether a tray face (0 to 17) can be carved into a class: any face but one already showing that class (a Class or Gilded face of it).</summary>
        public bool IsCarvable(UnitClass unitClass, int face)
        {
            if (face < 0 || face >= FACE_COUNT)
            {
                return false;
            }

            DieFace current = FaceOf(face);
            return !current.HasClass || current.Class != unitClass;
        }

        /// <summary>Gives a new prep its rolls and throws the dice when there are any.</summary>
        internal void StartRolls(int rolls, int act)
        {
            RollsLeft = rolls;
            ThrowOrClear(act);
        }

        /// <summary>Uses up one roll (a claim or a pass), then throws all 3 dice again while rolls are left.</summary>
        internal void UseRoll(int act)
        {
            RollsLeft--;
            ThrowOrClear(act);
        }

        /// <summary>Places the tutorial recruit on the first die that carries its class (each starting die misses one class, so at least two do).</summary>
        internal void SetFirstRecruit(CatalogEntry recruit, int act)
        {
            baseCards.CopyTo(throwCards, 0);
            for (int die = 0; die < dice.Length; die++)
            {
                for (int face = 0; face < RunRules.DIE_FACES; face++)
                {
                    DieFace candidate = dice[die].FaceAt(face);
                    if (candidate.Kind != FaceKind.Class || candidate.Class != recruit.Class)
                    {
                        continue;
                    }

                    throwFaces[die] = face;
                    throwClasses[die] = recruit.Class;
                    throwCards[die] = recruit;
                    baseCards[die] = recruit;
                    if (IsTriple)
                    {
                        // Keep the scripted recruit at its normal tier by breaking an opening triple.
                        int other = (die + 1) % dice.Length;
                        while (ThrownFace(other).Kind == FaceKind.Class && ThrownFace(other).Class == recruit.Class)
                        {
                            throwFaces[other] = (throwFaces[other] + 1) % RunRules.DIE_FACES;
                        }

                        Land(other, act);
                        baseCards[other] = throwCards[other];
                    }

                    return;
                }
            }
        }

        /// <summary>Lets go of every held die and throws all 3 again; the rolls left stay the same (a triple's claim).</summary>
        internal void ThrowAll(int act)
        {
            Array.Clear(locks, 0, locks.Length);
            Throw(act);
        }

        /// <summary>Holds a free die or lets go of a held one (<see cref="LockCheck"/> must allow holding).</summary>
        internal void ToggleLock(int die)
        {
            locks[die] = !locks[die];
        }

        /// <summary>
        /// New faces on the dice that are not held, then what they show; the rolls left stay the same. Wild faces take
        /// their class after the other dice landed. A throw that comes out a triple shows every unit die's unit one tier
        /// higher, and lets go of the held dice.
        /// </summary>
        internal void Throw(int act)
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
                if (!locks[die] && ThrownFace(die).Kind != FaceKind.Wild)
                {
                    Land(die, act);
                }
            }

            LandWilds(act);
            throwCards.CopyTo(baseCards, 0);
            if (IsTriple)
            {
                UpgradeTriple();
            }
        }

        /// <summary>
        /// Steady Hand, before a rethrow: every held die showing a unit from a Class, Gilded or Wild face shows a unit of its
        /// class <see cref="RunRules.STEADY_HAND_TIER_STEP"/> tier higher. A unit already at the top tier stays as it is,
        /// and so do Echo, Gold and Gear dice.
        /// </summary>
        internal void RaiseHeldUnits()
        {
            for (int die = 0; die < dice.Length; die++)
            {
                bool isUnitDie = MatchKind(ThrownFace(die).Kind) == FaceKind.Class && throwCards[die] != null;
                if (locks[die] && isUnitDie && throwCards[die].Tier < RunRules.TIERS)
                {
                    int tier = Math.Min(throwCards[die].Tier + RunRules.STEADY_HAND_TIER_STEP, RunRules.TIERS);
                    throwCards[die] = roller.DrawAtTier(throwClasses[die], tier, random);
                }
            }
        }

        /// <summary>The faces of the tray of this kind.</summary>
        public int CountFaces(FaceKind kind)
        {
            int count = 0;
            for (int face = 0; face < FACE_COUNT; face++)
            {
                count += FaceOf(face).Kind == kind ? 1 : 0;
            }

            return count;
        }

        /// <summary>Sets the throw and the rolls left straight from a save, without throwing; no die is held.</summary>
        /// <param name="classes">The class each die's unit shows (a Wild's taken class).</param>
        internal void Restore(CatalogEntry[] cards, int[] faces, UnitClass[] classes, int rollsLeft)
        {
            cards.CopyTo(throwCards, 0);
            cards.CopyTo(baseCards, 0);
            faces.CopyTo(throwFaces, 0);
            classes.CopyTo(throwClasses, 0);
            RollsLeft = rollsLeft;
            Array.Clear(locks, 0, locks.Length);
        }

        /// <summary>What a die shows once it landed on a face that is not Wild.</summary>
        private void Land(int die, int act)
        {
            DieFace face = ThrownFace(die);
            switch (face.Kind)
            {
                case FaceKind.Class:
                case FaceKind.Gilded:
                    int tierBonus = face.Kind == FaceKind.Gilded ? RunRules.GILDED_TIER_BONUS : 0;
                    throwClasses[die] = face.Class;
                    throwCards[die] = roller.RollUnit(face.Class, act, random, tierBonus);
                    break;
                case FaceKind.Echo:
                    throwCards[die] = Echo(act);
                    throwClasses[die] = throwCards[die]?.Class ?? default;
                    break;
                default:
                    throwClasses[die] = default;
                    throwCards[die] = null;
                    break;
            }
        }

        /// <summary>The unit type of a random owned unit, or with none owned a unit of a random run class at a rolled tier.</summary>
        private CatalogEntry Echo(int act)
        {
            IReadOnlyList<CatalogEntry> owned = ownedUnits();
            return owned.Count > 0 ? owned[random.NextInt(owned.Count)] : roller.RollUnit(roller.RollClass(random), act, random);
        }

        /// <summary>
        /// The freshly thrown Wild dice all take one class: the class the other dice show when they agree, else one of the
        /// classes they show at random, else (no other die shows a class) a random run class. A held Wild counts as
        /// showing its class.
        /// </summary>
        private void LandWilds(int act)
        {
            var wilds = new List<int>();
            var shown = new List<UnitClass>();
            for (int die = 0; die < dice.Length; die++)
            {
                DieFace face = ThrownFace(die);
                if (!locks[die] && face.Kind == FaceKind.Wild)
                {
                    wilds.Add(die);
                }
                else if (face.HasClass || face.Kind == FaceKind.Wild)
                {
                    shown.Add(throwClasses[die]);
                }
            }

            if (wilds.Count == 0)
            {
                return;
            }

            UnitClass unitClass = shown.Count == 0 ? roller.RollClass(random)
                : shown.TrueForAll(other => other == shown[0]) ? shown[0]
                : shown[random.NextInt(shown.Count)];
            foreach (int die in wilds)
            {
                throwClasses[die] = unitClass;
                throwCards[die] = roller.RollUnit(unitClass, act, random);
            }
        }

        /// <summary>Gold, Gear, Training (Big Training among them) and Echo faces match only their own kind; Class, Gilded and Wild faces are unit dice and match by class.</summary>
        private static FaceKind MatchKind(FaceKind kind)
        {
            switch (kind)
            {
                case FaceKind.Gilded:
                case FaceKind.Wild:
                    return FaceKind.Class;
                case FaceKind.BigTraining:
                    return FaceKind.Training;
                default:
                    return kind;
            }
        }

        private bool Matches(int die, int other)
        {
            FaceKind kind = MatchKind(ThrownFace(die).Kind);
            return kind == MatchKind(ThrownFace(other).Kind) && (kind != FaceKind.Class || throwClasses[die] == throwClasses[other]);
        }

        /// <summary>Whether a face would match what another die shows now (a Wild face matches any unit die).</summary>
        private bool FaceMatches(DieFace face, int other)
        {
            FaceKind otherKind = MatchKind(ThrownFace(other).Kind);
            if (face.Kind == FaceKind.Wild)
            {
                return otherKind == FaceKind.Class;
            }

            return MatchKind(face.Kind) == otherKind && (!face.HasClass || face.Class == throwClasses[other]);
        }

        private bool Completes(int die, DieFace face)
        {
            int first = (die + 1) % RunRules.DICE_COUNT;
            int second = (die + 2) % RunRules.DICE_COUNT;
            if (Shows(first) && Shows(second) && Matches(first, second) && FaceMatches(face, first))
            {
                return true;
            }

            for (int other = 0; other < RunRules.DICE_COUNT; other++)
            {
                if (other != die && locks[other] && FaceMatches(face, other))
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

        /// <summary>Every unit die of a triple shows a unit one tier higher (a Gilded face's on top of its own); Echo, Gold and Gear dice stay as they are.</summary>
        private void UpgradeTriple()
        {
            Array.Clear(locks, 0, locks.Length);
            for (int die = 0; die < dice.Length; die++)
            {
                if (MatchKind(ThrownFace(die).Kind) == FaceKind.Class)
                {
                    int tier = Math.Min(throwCards[die].Tier + RunRules.DICE_TRIPLE_TIER_BONUS, RunRules.TIERS);
                    throwCards[die] = roller.DrawAtTier(throwClasses[die], tier, random);
                }
            }
        }

        private void SetFace(int face, DieFace dieFace)
        {
            dice[face / RunRules.DIE_FACES].SetFace(face % RunRules.DIE_FACES, dieFace);
        }

        private void ThrowOrClear(int act)
        {
            if (RollsLeft > 0)
            {
                ThrowAll(act);
                return;
            }

            Array.Clear(locks, 0, locks.Length);
            Array.Clear(throwCards, 0, throwCards.Length);
            Array.Clear(baseCards, 0, baseCards.Length);
            Array.Clear(throwClasses, 0, throwClasses.Length);
            Array.Clear(throwFaces, 0, throwFaces.Length);
        }
    }
}
