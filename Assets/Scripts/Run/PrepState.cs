using System;
using System.Collections.Generic;
using System.Linq;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The player's prep screen state: gold, the Recruit dice, bench and board (every unit with its own
    /// rank, XP and gear), the Armory of unworn gear and the gear shop. Every change goes through its methods, which return a
    /// <see cref="PrepResult"/> (nothing changes unless it is Ok). All randomness comes from one seeded generator, so the
    /// same seed and the same actions always give the same throws.
    /// </summary>
    public sealed class PrepState
    {
        private readonly SeededRandom random;
        private readonly DiceTray dice;
        private readonly RunBonuses bonuses;
        private readonly Roster roster;
        private readonly Armory armory = new Armory();
        private readonly GearCatalog gearCatalog;
        private readonly GearShop gearShop;
        private OwnedGear[] gearPick = Array.Empty<OwnedGear>();

        /// <param name="seed">Seeds the class rotation, the starting dice (<see cref="StartingDice"/>) and every dice throw of the run. The first prep gets <see cref="RunRules.DICE_FIRST_PREP_ROLLS"/> rolls.</param>
        /// <param name="gear">The gear the run can hand out; none when null (the practice loop).</param>
        public PrepState(UnitCatalog catalog, int seed, int startingGold = 0, GearCatalog gear = null, UnitClass? requiredClass = null)
        {
            gearCatalog = gear ?? GearCatalog.Empty;
            bonuses = new RunBonuses();
            roster = new Roster(bonuses);
            random = new SeededRandom(seed);
            Classes = ClassRotation.Pick(random, requiredClass);
            dice = new DiceTray(new DiceRoller(catalog, Classes), random, StartingDice.Roll(Classes, random), OwnedUnitTypes);
            dice.StartRolls(RunRules.DICE_FIRST_PREP_ROLLS, Act);
            gearShop = new GearShop(gearCatalog, bonuses);
            gearShop.Reroll(random);
            Gold = startingGold;
        }

        private PrepState(UnitCatalog catalog, GearCatalog gear, PrepSaveData data, RunBonuses bonuses)
        {
            gearCatalog = gear;
            this.bonuses = bonuses;
            roster = new Roster(bonuses);
            PrepSaveReader.CheckCounters(data);
            random = SeededRandom.FromState(data.randomState);
            Classes = PrepSaveReader.ReadClasses(data);
            dice = new DiceTray(new DiceRoller(catalog, Classes), random, PrepSaveReader.ReadDiceFaces(data, Classes), OwnedUnitTypes, PrepSaveReader.ReadSpareFaces(data, Classes));
            PrepSaveReader.ReadThrow(dice, catalog, data);

            PrepSaveReader.ReadUnits(roster, catalog, gear, bonuses, Classes, data);
            PrepSaveReader.ReadArmory(armory, gear, data);
            gearPick = PrepSaveReader.ReadGearPick(gear, data);
            gearShop = new GearShop(gear, bonuses);
            PrepSaveReader.ReadGearShop(gearShop, data);
            Gold = data.gold;
            RetrainUsed = data.retrainUsed;
            RethrowsThisPrep = data.rethrowsThisPrep;
        }

        /// <summary>Raised after every change; <see cref="Version"/> goes up with it.</summary>
        public event Action OnChanged;

        /// <summary>Raised after <see cref="OnChanged"/> when a claimed or received unit (<see cref="ClaimFace"/>, <see cref="AcquireUnit"/>) took a bench slot.</summary>
        public event Action<Slot> OnUnitJoined;

        /// <summary>Raised after <see cref="OnChanged"/> when a unit was released (<see cref="ReleaseUnit"/>), with the unit as it was; a run gives hearts back for it.</summary>
        public event Action<OwnedUnit> OnUnitReleased;

        /// <summary>Raised after <see cref="OnChanged"/> when a unit was trained with a copy (<see cref="TrainUnit"/>) or a Training die (<see cref="ClaimTraining"/>), so a screen can show what happened.</summary>
        public event Action<TrainInfo> OnTrained;

        /// <summary>Raised after <see cref="OnChanged"/> when a unit made a promotion pick (<see cref="PromoteUnit"/>, <see cref="AscendUnit"/>) or switched branch, with its slot.</summary>
        public event Action<Slot> OnPromoted;

        /// <summary>Raised after <see cref="OnChanged"/> for every unit on the board that ranked up from a fight (<see cref="CompleteFight"/>), with its slot, its rank before and its new rank.</summary>
        public event Action<Slot, int, int> OnRankedUp;

        /// <summary>Raised after <see cref="OnChanged"/> when the Recruit dice show a new throw: a rethrow, the next roll after a claim or a pass, the free throw after a triple's claim, or a new prep's first throw.</summary>
        public event Action OnDiceThrown;

        /// <summary>Raised after <see cref="OnUnitJoined"/> with the die (0 to 2) whose face was claimed.</summary>
        public event Action<int> OnFaceClaimed;

        /// <summary>Raised after <see cref="OnChanged"/> when a roll was passed without a claim.</summary>
        public event Action OnRollPassed;

        /// <summary>Goes up by one on every successful action, so a screen can redraw when it differs from what it drew.</summary>
        public int Version { get; private set; }

        public int Gold { get; private set; }

        /// <summary>The run's leader and boons and the rule numbers they change; none in the practice loop.</summary>
        public RunBonuses Bonuses => bonuses;

        /// <summary>Whether this prep's free branch switch (Retrain, <see cref="RetrainUnit"/>) is used up.</summary>
        public bool RetrainUsed { get; private set; }

        /// <summary>The Rethrows this prep has had, free or paid; back to 0 after each fight or lost try.</summary>
        public int RethrowsThisPrep { get; private set; }

        /// <summary>
        /// The gold the next Rethrow costs: none for this prep's first with Loaded Dice, else <see cref="RunRules.RethrowCost"/>
        /// of the paid Rethrows so far this prep (2, 3, 4 …).
        /// </summary>
        public int RethrowCost
        {
            get
            {
                bool hasFree = bonuses.HasFreeRethrow;
                if (hasFree && RethrowsThisPrep == 0)
                {
                    return 0;
                }

                return RunRules.RethrowCost(RethrowsThisPrep - (hasFree ? 1 : 0));
            }
        }

        /// <summary>The 6 classes whose units this run's dice show.</summary>
        public IReadOnlyList<UnitClass> Classes { get; }

        /// <summary>The Act the run is in: it sets the board size, the unit pool, the recruits' level and the XP scale.</summary>
        public int Act => RunRules.CURRENT_ACT;

        /// <summary>How many units the board holds: the Act's size (<see cref="RunRules.ActBoardSize"/>) plus any boon's bonus.</summary>
        public int BoardSize => RunRules.ActBoardSize(Act) + bonuses.BoardBonus;

        /// <summary>The Recruit dice, the only way prep recruits units.</summary>
        public DiceTray Dice => dice;

        public Roster Roster => roster;

        /// <summary>The pieces of gear the player owns that no unit wears.</summary>
        public Armory Armory => armory;

        /// <summary>Every piece of gear the run can hand out, with its price and its fight version.</summary>
        public GearCatalog Gear => gearCatalog;

        /// <summary>Whether this run has any gear at all (the practice loop has none, so the prep screen hides its gear).</summary>
        public bool HasGear => gearCatalog.Entries.Count > 0;

        /// <summary>The normal pieces for sale this prep.</summary>
        public GearShop GearShop => gearShop;

        /// <summary>The pieces of an open Gear pick (a claimed Gear pair or triple), one of which goes to the Armory; empty when none is open.</summary>
        public IReadOnlyList<OwnedGear> GearPick => gearPick;

        /// <summary>
        /// The bonus levels the claim of a die (0 to 2) in the current throw carries, 0 for a die that shows no unit. Fielded,
        /// each is +1 level (<see cref="ClaimRankAt"/>); used to train, each is +<see cref="RunRules.TRAINING_BONUS_PERCENT_PER_LEVEL"/>
        /// percent of the copy's flat training XP (<see cref="RunRules.CopyTrainingXp"/>). They add up: a pair
        /// (<see cref="RunBonuses.PairBonusLevels"/>) or a triple (<see cref="RunRules.TRIPLE_BONUS_LEVELS"/>; an Echo's is
        /// <see cref="RunRules.ECHO_COMBO_BONUS_LEVELS"/>), <see cref="RunRules.GILDED_BONUS_LEVELS"/> on a Gilded face, and the
        /// levels Steady Hand gave the die (<see cref="DiceTray.SteadyLevelsAt"/>).
        /// </summary>
        public int BonusLevelsAt(int die)
        {
            if (!dice.Shows(die) || !dice.ThrownFace(die).ShowsUnit)
            {
                return 0;
            }

            DieFace face = dice.ThrownFace(die);
            int levels = dice.SteadyLevelsAt(die);
            switch (dice.ComboAt(die))
            {
                case DiceCombo.Pair:
                    levels += bonuses.PairBonusLevels;
                    break;
                case DiceCombo.Triple:
                    levels += face.Kind == FaceKind.Echo ? RunRules.ECHO_COMBO_BONUS_LEVELS : RunRules.TRIPLE_BONUS_LEVELS;
                    break;
            }

            return levels + (face.Kind == FaceKind.Gilded ? RunRules.GILDED_BONUS_LEVELS : 0);
        }

        /// <summary>
        /// The rank a die (0 to 2) of the current throw claims at: the Act's starting level (<see cref="RunRules.ActStartingLevel"/>), plus
        /// <see cref="BonusLevelsAt"/>, plus <see cref="RunBonuses.RecruitRankBonus"/> (never past the top rank).
        /// </summary>
        public int ClaimRankAt(int die)
        {
            int rank = RunRules.ActStartingLevel(Act) + BonusLevelsAt(die) + bonuses.RecruitRankBonus;
            return Math.Min(rank, SimulationRules.MAX_RANK);
        }

        /// <summary>
        /// Claims what a die (0 to 2) shows in the current throw, for free. A unit (Class, Gilded, Wild or Echo face) joins
        /// the first free bench slot at <see cref="ClaimRankAt"/>. A Gold face pays <see cref="RunBonuses.GoldFaceGold"/>
        /// gold (<see cref="RunRules.GOLD_FACE_COMBO_GOLD"/> more in a pair or a triple), and any die of a pair pays
        /// <see cref="RunBonuses.PairClaimGold"/> more (Lucky Pairs). A Gear face gives a random normal
        /// piece to the Armory, or in a pair or a triple opens a <see cref="GearPick"/> of
        /// <see cref="RunRules.GEAR_PICK_PIECES"/>. A Training face is refused: it is claimed by dragging it onto a unit
        /// (<see cref="ClaimTraining"/>). A claim uses up a roll, and the dice are thrown again at once while rolls are
        /// left. A triple's claim keeps the roll: all 3 dice are thrown again for free.
        /// </summary>
        public PrepResult ClaimFace(int die)
        {
            PrepResult claimable = CheckClaimable(die);
            if (claimable != PrepResult.Ok)
            {
                return claimable;
            }

            DieFace face = dice.ThrownFace(die);
            if (face.IsTraining)
            {
                return PrepResult.DragOntoUnit;
            }

            DiceCombo combo = dice.ComboAt(die);
            bool inCombo = combo != DiceCombo.None;
            if (face.ShowsUnit && !roster.HasFreeBenchSlot)
            {
                return PrepResult.BenchFull;
            }

            if (face.Kind == FaceKind.Gear && inCombo && gearPick.Length > 0)
            {
                return PrepResult.GearPickOpen;
            }

            CatalogEntry card = dice.CardAt(die);
            int rank = ClaimRankAt(die);
            int bonusLevels = BonusLevelsAt(die);
            UseClaimedRoll();
            if (face.Kind == FaceKind.Gear)
            {
                ClaimGear(inCombo);
            }
            else if (face.Kind != FaceKind.Gold)
            {
                TakeIn(new OwnedUnit(card, rank, bonusLevels: bonusLevels));
            }

            int gold = ClaimGold(face.Kind, combo);
            if (gold > 0)
            {
                AddGold(gold);
            }

            OnFaceClaimed?.Invoke(die);
            RaiseIfThrown();
            return PrepResult.Ok;
        }

        /// <summary>
        /// Claims a Training or Big Training die (0 to 2) of the current throw by training the unit in
        /// <paramref name="target"/>, any unit the player owns: it gains <see cref="TrainingXpAt"/>. The claim uses up the
        /// roll like any other (a triple's keeps it, all 3 dice thrown again).
        /// </summary>
        public PrepResult ClaimTraining(int die, Slot target)
        {
            PrepResult result = CheckClaimTraining(die, target, out TrainInfo info);
            if (result != PrepResult.Ok)
            {
                return result;
            }

            UseClaimedRoll();
            roster.TrainWithFace(target, info.XpGained);
            NotifyChanged();
            OnTrained?.Invoke(info);
            OnFaceClaimed?.Invoke(die);
            RaiseIfThrown();
            return PrepResult.Ok;
        }

        /// <summary>Whether <see cref="ClaimTraining"/> would work and the reason when it would not; when it would, <paramref name="preview"/> says the XP and rank it would give. Changes nothing.</summary>
        public PrepResult CheckClaimTraining(int die, Slot target, out TrainInfo preview)
        {
            preview = default;
            PrepResult check = CheckClaimable(die);
            if (check != PrepResult.Ok)
            {
                return check;
            }

            if (!dice.ThrownFace(die).IsTraining)
            {
                return PrepResult.InvalidCard;
            }

            return roster.CheckFaceTraining(target, TrainingXpAt(die), out preview);
        }

        /// <summary>
        /// The XP a die (0 to 2) showing a Training face gives when claimed (<see cref="RunRules.TrainingFaceXp"/>):
        /// <see cref="RunBonuses.TrainXp"/>, twice that for Big Training, times the Act's XP scale, and half as much again
        /// (rounded down) in a pair or a triple.
        /// </summary>
        public int TrainingXpAt(int die)
        {
            DieFace face = dice.ThrownFace(die);
            bool inCombo = dice.ComboAt(die) != DiceCombo.None;
            return RunRules.TrainingFaceXp(bonuses.TrainXp, face.Kind == FaceKind.BigTraining, inCombo, Act);
        }

        /// <summary>
        /// The XP a unit gets when a copy claimed with the die (0 to 2) as it shows now trains it: the flat training XP raised by
        /// the die's bonus levels (<see cref="RunRules.CopyTrainingXp"/>); the XP the copy earns in fights comes on top later.
        /// </summary>
        public int CopyTrainingXpAt(int die)
        {
            return RunRules.CopyTrainingXp(bonuses.TrainXp, BonusLevelsAt(die), Act);
        }

        /// <summary>Takes one piece of the open <see cref="GearPick"/> (0 to its count less 1) into the Armory and closes the pick.</summary>
        public PrepResult ChooseGearPick(int index)
        {
            if (index < 0 || index >= gearPick.Length)
            {
                return PrepResult.InvalidGear;
            }

            armory.Add(gearPick[index]);
            gearPick = Array.Empty<OwnedGear>();
            NotifyChanged();
            return PrepResult.Ok;
        }

        /// <summary>Holds a die (0 to 2) for the next rethrow, or lets go of a held one. Holding is free; see <see cref="DiceTray.LockCheck"/> for when it is refused.</summary>
        public PrepResult ToggleLock(int die)
        {
            if (die < 0 || die >= RunRules.DICE_COUNT)
            {
                return PrepResult.InvalidCard;
            }

            if (!dice.IsLocked(die))
            {
                PrepResult check = dice.LockCheck(die);
                if (check != PrepResult.Ok)
                {
                    return check;
                }
            }

            dice.ToggleLock(die);
            NotifyChanged();
            return PrepResult.Ok;
        }

        /// <summary>
        /// Pays <see cref="RethrowCost"/> gold for a new throw of the same roll: the held dice keep their faces and units
        /// (with Steady Hand they gain a bonus level first), the rest are thrown again. The rolls left stay the same.
        /// </summary>
        public PrepResult Rethrow()
        {
            if (dice.RollsLeft == 0)
            {
                return PrepResult.NoRollsLeft;
            }

            int cost = RethrowCost;
            if (Gold < cost)
            {
                return PrepResult.NotEnoughGold;
            }

            Gold -= cost;
            RethrowsThisPrep++;
            if (bonuses.RaisesHeldDice)
            {
                dice.GrowHeldBonuses();
            }

            dice.Throw(Act);
            NotifyChanged();
            OnDiceThrown?.Invoke();
            return PrepResult.Ok;
        }

        /// <summary>Uses up a roll without claiming anything; the dice are thrown again at once while rolls are left.</summary>
        public PrepResult PassRoll()
        {
            if (dice.RollsLeft == 0)
            {
                return PrepResult.NoRollsLeft;
            }

            dice.UseRoll(Act);
            NotifyChanged();
            OnRollPassed?.Invoke();
            RaiseIfThrown();
            return PrepResult.Ok;
        }

        /// <summary>
        /// Takes in a unit that did not come from the dice (an elite reward, the merchant, an event). It costs
        /// <paramref name="price"/> gold (0 when free) and joins at the given rank. It needs a free bench slot. Raises
        /// the same events as a claimed face.
        /// </summary>
        public PrepResult AcquireUnit(CatalogEntry entry, int rank, int price)
        {
            if (price < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(price));
            }

            if (Gold < price)
            {
                return PrepResult.NotEnoughGold;
            }

            if (!roster.HasFreeBenchSlot)
            {
                return PrepResult.BenchFull;
            }

            Gold -= price;
            TakeIn(new OwnedUnit(entry, rank));
            return PrepResult.Ok;
        }

        /// <summary>Releases the unit in a slot: it leaves the party and gives no gold back (<see cref="OnUnitReleased"/> lets a run refund hearts).</summary>
        public PrepResult ReleaseUnit(Slot slot)
        {
            PrepResult check = Roster.Validate(slot);
            if (check != PrepResult.Ok)
            {
                return check;
            }

            OwnedUnit unit = roster.Get(slot);
            if (unit == null)
            {
                return PrepResult.EmptySlot;
            }

            roster.Remove(slot);
            StoreGearOf(unit);
            OnUnitReleased?.Invoke(unit);
            NotifyChanged();
            return PrepResult.Ok;
        }

        /// <summary>Moves a unit; a unit already in the target slot swaps places with it. The board holds at most <see cref="BoardSize"/> units.</summary>
        public PrepResult MoveUnit(Slot from, Slot to)
        {
            PrepResult result = roster.Move(from, to, BoardSize);
            if (result == PrepResult.Ok)
            {
                NotifyChanged();
            }

            return result;
        }

        /// <summary>Whether <see cref="MoveUnit"/> would work, and the reason when it would not (Ok, or what the refusal would be). Changes nothing.</summary>
        public PrepResult CheckMove(Slot from, Slot to)
        {
            return roster.CheckMove(from, to, BoardSize);
        }

        /// <summary>
        /// Trains the unit in <paramref name="target"/> with the copy in <paramref name="copy"/>, a unit of the same
        /// class in another slot: the target gains <see cref="RunBonuses.TrainXp"/> times the Act's XP scale, raised by the copy's
        /// bonus levels (<see cref="RunRules.CopyTrainingXp"/>), plus the XP the copy earned since it joined, and the copy is used up.
        /// </summary>
        public PrepResult TrainUnit(Slot copy, Slot target)
        {
            OwnedUnit source = Roster.Validate(copy) == PrepResult.Ok ? roster.Get(copy) : null;
            PrepResult result = roster.Train(copy, target, out TrainInfo info);
            if (result == PrepResult.Ok)
            {
                StoreGearOf(source);
                NotifyChanged();
                OnTrained?.Invoke(info);
            }

            return result;
        }

        /// <summary>Whether <see cref="TrainUnit"/> would work and the reason when it would not; when it would, <paramref name="preview"/> says the XP and rank it would give. Changes nothing.</summary>
        public PrepResult CheckTrain(Slot copy, Slot target, out TrainInfo preview)
        {
            return roster.CheckTrain(copy, target, out preview);
        }

        /// <summary>
        /// Makes the next open promotion pick of the unit in a slot (<see cref="OwnedUnit.NextPick"/>: its branch, that
        /// branch's upgrade or its capstone) with the option the player chose. Any time during prep; each pick is for good.
        /// </summary>
        public PrepResult PromoteUnit(Slot slot, PickOption option)
        {
            PrepResult result = CheckPromote(slot, option);
            if (result == PrepResult.Ok)
            {
                OwnedUnit unit = roster.Get(slot);
                unit.Pick(unit.NextPick, option);
                NotifyChanged();
                OnPromoted?.Invoke(slot);
            }

            return result;
        }

        /// <summary>Whether <see cref="PromoteUnit"/> would work, and the reason when it would not. Changes nothing.</summary>
        public PrepResult CheckPromote(Slot slot, PickOption option)
        {
            PrepResult check = Roster.Validate(slot);
            if (check != PrepResult.Ok)
            {
                return check;
            }

            OwnedUnit unit = roster.Get(slot);
            if (unit == null)
            {
                return PrepResult.EmptySlot;
            }

            if (option != PickOption.First && option != PickOption.Second)
            {
                return PrepResult.NoSuchOption;
            }

            PromotionPick pick = unit.NextPick;
            if (pick == PromotionPick.None)
            {
                return unit.Branch == PickOption.None ? PrepResult.NotPromotable : PrepResult.AlreadyPromoted;
            }

            return unit.Entry.Options.Has(pick, unit.Branch, option) ? PrepResult.Ok : PrepResult.NoSuchOption;
        }

        /// <summary>
        /// The classes whose rule Ascension offers the unit in a slot: those of the run's <see cref="Classes"/> that work on it,
        /// never its own, whether or not the pick is open yet. None for an empty slot.
        /// </summary>
        public IReadOnlyList<UnitClass> AscensionChoices(Slot slot)
        {
            var choices = new List<UnitClass>();
            OwnedUnit unit = Roster.Validate(slot) == PrepResult.Ok ? roster.Get(slot) : null;
            if (unit == null)
            {
                return choices;
            }

            foreach (UnitClass unitClass in Classes)
            {
                if (unit.Entry.CanAscendTo(unitClass))
                {
                    choices.Add(unitClass);
                }
            }

            return choices;
        }

        /// <summary>Ascension, the fourth pick: the unit in a slot takes another class's rule for good, any time during prep.</summary>
        public PrepResult AscendUnit(Slot slot, UnitClass unitClass)
        {
            PrepResult result = CheckAscend(slot, unitClass);
            if (result == PrepResult.Ok)
            {
                roster.Get(slot).Ascend(unitClass);
                NotifyChanged();
                OnPromoted?.Invoke(slot);
            }

            return result;
        }

        /// <summary>Whether <see cref="AscendUnit"/> would work, and the reason when it would not. Changes nothing.</summary>
        public PrepResult CheckAscend(Slot slot, UnitClass unitClass)
        {
            PrepResult check = Roster.Validate(slot);
            if (check != PrepResult.Ok)
            {
                return check;
            }

            OwnedUnit unit = roster.Get(slot);
            if (unit == null)
            {
                return PrepResult.EmptySlot;
            }

            if (unit.NextPick != PromotionPick.Ascension)
            {
                return unit.Picks.Ascended.HasValue ? PrepResult.AlreadyPromoted : PrepResult.NotPromotable;
            }

            return AscensionChoices(slot).Contains(unitClass) ? PrepResult.Ok : PrepResult.NoSuchOption;
        }

        /// <summary>
        /// Retrain: switches a promoted unit in a slot to its other branch, free, and clears its upgrade so that pick opens
        /// again; its capstone stays. Only with the Retrain boon, and once per prep (it is free again after each fight).
        /// </summary>
        public PrepResult RetrainUnit(Slot slot)
        {
            PrepResult result = CheckRetrain(slot);
            if (result == PrepResult.Ok)
            {
                roster.Get(slot).SwitchBranch();
                RetrainUsed = true;
                NotifyChanged();
                OnPromoted?.Invoke(slot);
            }

            return result;
        }

        /// <summary>Whether <see cref="RetrainUnit"/> would work, and the reason when it would not. Changes nothing.</summary>
        public PrepResult CheckRetrain(Slot slot)
        {
            PrepResult check = Roster.Validate(slot);
            if (check != PrepResult.Ok)
            {
                return check;
            }

            OwnedUnit unit = roster.Get(slot);
            if (unit == null)
            {
                return PrepResult.EmptySlot;
            }

            if (!bonuses.CanRetrain || unit.Branch == PickOption.None)
            {
                return PrepResult.NotRetrainable;
            }

            return RetrainUsed ? PrepResult.RetrainUsed : PrepResult.Ok;
        }

        /// <summary>Puts the Armory piece at <paramref name="armoryIndex"/> on a free gear slot of the unit in <paramref name="unit"/>. Free.</summary>
        public PrepResult EquipGear(int armoryIndex, Slot unit)
        {
            PrepResult result = CheckEquipGear(armoryIndex, unit);
            if (result == PrepResult.Ok)
            {
                roster.Get(unit).Wear(armory.TakeAt(armoryIndex));
                NotifyChanged();
            }

            return result;
        }

        /// <summary>Whether <see cref="EquipGear"/> would work, and the reason when it would not. Changes nothing.</summary>
        public PrepResult CheckEquipGear(int armoryIndex, Slot unit)
        {
            return GearRules.CheckEquip(roster, armory, armoryIndex, unit);
        }

        /// <summary>Takes the piece at <paramref name="gearIndex"/> off the unit in <paramref name="unit"/> and puts it in the Armory. Free.</summary>
        public PrepResult UnequipGear(Slot unit, int gearIndex)
        {
            PrepResult result = CheckUnequipGear(unit, gearIndex);
            if (result == PrepResult.Ok)
            {
                armory.Add(roster.Get(unit).TakeOff(gearIndex));
                NotifyChanged();
            }

            return result;
        }

        /// <summary>Whether <see cref="UnequipGear"/> would work, and the reason when it would not. Changes nothing.</summary>
        public PrepResult CheckUnequipGear(Slot unit, int gearIndex)
        {
            return GearRules.CheckUnequip(roster, unit, gearIndex);
        }

        /// <summary>Moves the piece at <paramref name="gearIndex"/> of the unit in <paramref name="from"/> straight onto a free gear slot of the unit in <paramref name="to"/>. Free.</summary>
        public PrepResult MoveGear(Slot from, int gearIndex, Slot to)
        {
            PrepResult result = CheckMoveGear(from, gearIndex, to);
            if (result == PrepResult.Ok)
            {
                roster.Get(to).Wear(roster.Get(from).TakeOff(gearIndex));
                NotifyChanged();
            }

            return result;
        }

        /// <summary>Whether <see cref="MoveGear"/> would work, and the reason when it would not. Changes nothing.</summary>
        public PrepResult CheckMoveGear(Slot from, int gearIndex, Slot to)
        {
            return GearRules.CheckMove(roster, from, gearIndex, to);
        }

        /// <summary>What selling a piece gives back (<see cref="RunBonuses.SellPrice"/>).</summary>
        public int SellPriceOf(OwnedGear piece)
        {
            return bonuses.SellPrice(gearCatalog.Find(piece));
        }

        /// <summary>Sells the Armory piece at <paramref name="armoryIndex"/> for its sell price (<see cref="SellPriceOf"/>).</summary>
        public PrepResult SellGear(int armoryIndex)
        {
            PrepResult result = CheckSellGear(armoryIndex);
            if (result == PrepResult.Ok)
            {
                Gold += SellPriceOf(armory.TakeAt(armoryIndex));
                NotifyChanged();
            }

            return result;
        }

        /// <summary>Whether <see cref="SellGear"/> would work, and the reason when it would not. Changes nothing.</summary>
        public PrepResult CheckSellGear(int armoryIndex)
        {
            return GearRules.CheckSell(armory, armoryIndex);
        }

        /// <summary>Takes the piece at <paramref name="gearIndex"/> off the unit in <paramref name="unit"/> and sells it at once, for the same price as from the Armory.</summary>
        public PrepResult SellWornGear(Slot unit, int gearIndex)
        {
            PrepResult result = CheckSellWornGear(unit, gearIndex);
            if (result == PrepResult.Ok)
            {
                Gold += SellPriceOf(roster.Get(unit).TakeOff(gearIndex));
                NotifyChanged();
            }

            return result;
        }

        /// <summary>Whether <see cref="SellWornGear"/> would work, and the reason when it would not. Changes nothing.</summary>
        public PrepResult CheckSellWornGear(Slot unit, int gearIndex)
        {
            return GearRules.CheckUnequip(roster, unit, gearIndex);
        }

        /// <summary>Buys the gear shop's card at <paramref name="index"/> for its price (<see cref="GearShop.PriceAt"/>): the piece goes to the Armory and the card is left empty.</summary>
        public PrepResult BuyGear(int index)
        {
            PrepResult result = CheckBuyGear(index);
            if (result == PrepResult.Ok)
            {
                Gold -= gearShop.PriceAt(index);
                armory.Add(gearShop.TakeAt(index));
                NotifyChanged();
            }

            return result;
        }

        /// <summary>Whether <see cref="BuyGear"/> would work, and the reason when it would not. Changes nothing.</summary>
        public PrepResult CheckBuyGear(int index)
        {
            return gearShop.CheckBuy(index, Gold);
        }

        /// <summary>Pays <see cref="RunRules.GEAR_REROLL_COST"/> gold for a new set of gear shop cards; it clears the freeze.</summary>
        public PrepResult RerollGearShop()
        {
            PrepResult result = CheckRerollGearShop();
            if (result == PrepResult.Ok)
            {
                Gold -= RunRules.GEAR_REROLL_COST;
                gearShop.Reroll(random);
                NotifyChanged();
            }

            return result;
        }

        /// <summary>Whether <see cref="RerollGearShop"/> would work, and the reason when it would not. Changes nothing.</summary>
        public PrepResult CheckRerollGearShop()
        {
            return Gold < RunRules.GEAR_REROLL_COST ? PrepResult.NotEnoughGold : PrepResult.Ok;
        }

        /// <summary>Freezes the gear shop's cards through the next refresh after a win, or lifts the freeze. Always Ok.</summary>
        public PrepResult ToggleGearShopFreeze()
        {
            gearShop.ToggleFreeze();
            NotifyChanged();
            return PrepResult.Ok;
        }

        /// <summary>Whether <see cref="ToggleGearShopFreeze"/> would work: it always does.</summary>
        public PrepResult CheckToggleGearShopFreeze()
        {
            return PrepResult.Ok;
        }

        /// <summary>Gives the player a piece of gear (a reward, an event): it goes to the Armory.</summary>
        /// <exception cref="ArgumentException">The run's gear catalog doesn't have the piece.</exception>
        internal void AddGear(OwnedGear piece)
        {
            if (gearCatalog.Find(piece) == null)
            {
                throw new ArgumentException("The gear catalog has no piece " + piece + ".", nameof(piece));
            }

            armory.Add(piece);
            NotifyChanged();
        }

        /// <summary>A new set of gear shop cards, free, after the leader changed the shop's size (Quartermaster).</summary>
        internal void RefillGearShop()
        {
            gearShop.Reroll(random);
            NotifyChanged();
        }

        /// <summary>Puts every piece a unit leaving the party wore in the Armory (no change is raised).</summary>
        internal void StoreGearOf(OwnedUnit unit)
        {
            armory.AddAll(unit.TakeOffAll());
        }

        /// <summary>
        /// Call after each fight: after a win <see cref="RunRules.WIN_UNIT_XP"/> for every unit on the board and
        /// <see cref="RunBonuses.BenchXp"/> for every bench unit (both times the Act's XP scale), then the next prep's
        /// <see cref="RunBonuses.RollsPerPrep"/> rolls and their first throw, and after a win the gear shop's free
        /// refresh (<see cref="GearShop.RefreshAfterWin"/>). Gold income is separate (<see cref="AddGold"/>), since the practice loop and the real run pay
        /// different amounts.
        /// </summary>
        public void CompleteFight(FightOutcome outcome)
        {
            RetrainUsed = false;
            RethrowsThisPrep = 0;
            List<(Slot Slot, int Before, int After)> rankedUp = GiveBoardXp(outcome);
            dice.StartRolls(bonuses.RollsPerPrep, Act);
            if (outcome == FightOutcome.Win)
            {
                gearShop.RefreshAfterWin(random);
            }

            NotifyChanged();
            foreach ((Slot slot, int before, int after) in rankedUp)
            {
                OnRankedUp?.Invoke(slot, before, after);
            }

            RaiseIfThrown();
        }

        /// <summary>Call after a run's lost try instead of <see cref="CompleteFight"/>: it gives nothing, no XP, no rolls and no gear shop refresh, so the retry's prep has no dice to throw.</summary>
        public void CompleteLostTry()
        {
            RetrainUsed = false;
            RethrowsThisPrep = 0;
            dice.StartRolls(0, Act);
            NotifyChanged();
        }

        public void AddGold(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            Gold += amount;
            NotifyChanged();
        }

        /// <summary>Pays gold outside prep's own purchases (an event's cost, a merchant's piece). Refused, and nothing changes, when there is not enough.</summary>
        public PrepResult SpendGold(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (Gold < amount)
            {
                return PrepResult.NotEnoughGold;
            }

            Gold -= amount;
            NotifyChanged();
            return PrepResult.Ok;
        }

        /// <summary>The board as team A for a fight, each unit keeping its rank, cell, promoted move and gear.</summary>
        /// <param name="definitionOf">Turns a catalog id and the unit's move form into the unit's stats and move (the game layer supplies it).</param>
        public TeamSetup BuildTeam(Func<string, MoveForm, UnitDefinition> definitionOf)
        {
            return TeamBuilder.Build(roster, definitionOf, gearCatalog);
        }

        /// <summary>Everything that has to be saved so that <see cref="Restore"/> gives back the same state, dice and random numbers included.</summary>
        public PrepSaveData Save()
        {
            return PrepSaveWriter.Write(this, random.State);
        }

        /// <summary>Rebuilds a prep state from <see cref="Save"/>, refusing data that does not fit the catalog or the rules (<see cref="RunSaveException"/>).</summary>
        /// <param name="gear">The gear the run can hand out; none when null (the practice loop).</param>
        /// <param name="bonuses">The run's leader and boons, rebuilt from the run's save before the prep state; none when null (the practice loop).</param>
        public static PrepState Restore(UnitCatalog catalog, PrepSaveData data, GearCatalog gear = null, RunBonuses bonuses = null)
        {
            RunSaveException.Require(data != null, "The save has no prep state.");
            return new PrepState(catalog, gear ?? GearCatalog.Empty, data, bonuses ?? new RunBonuses());
        }

        /// <summary>Raises <see cref="OnChanged"/> after the run changed a unit directly (a unit coming back), so the screens redraw.</summary>
        internal void NotifyUnitsChanged()
        {
            NotifyChanged();
        }

        private void TakeIn(OwnedUnit unit)
        {
            Slot landed = roster.Add(unit);
            NotifyChanged();
            OnUnitJoined?.Invoke(landed);
        }

        /// <summary>A won fight's XP for every unit on the board and the bench's XP (Reserves Drill), scaled by the Act; nothing for a loss. Returns the board units that ranked up.</summary>
        private List<(Slot Slot, int Before, int After)> GiveBoardXp(FightOutcome outcome)
        {
            bool isWin = outcome == FightOutcome.Win;
            int scale = RunRules.ActXpScale(Act);
            int amount = isWin ? RunRules.WIN_UNIT_XP * scale : 0;
            int benchAmount = isWin ? bonuses.BenchXp * scale : 0;
            var rankedUp = new List<(Slot, int, int)>();
            foreach ((Slot slot, OwnedUnit unit) in roster.Occupied())
            {
                if (slot.IsBench)
                {
                    unit.AddXp(benchAmount);
                }
                else
                {
                    int before = unit.Rank;
                    if (unit.AddXp(amount) > 0)
                    {
                        rankedUp.Add((slot, before, unit.Rank));
                    }
                }
            }

            return rankedUp;
        }

        private void NotifyChanged()
        {
            Version++;
            OnChanged?.Invoke();
        }

        /// <summary>Why a die (0 to 2) can't be claimed now, or Ok: it needs rolls left and something shown on it.</summary>
        private PrepResult CheckClaimable(int die)
        {
            if (die < 0 || die >= RunRules.DICE_COUNT)
            {
                return PrepResult.InvalidCard;
            }

            if (dice.RollsLeft == 0)
            {
                return PrepResult.NoRollsLeft;
            }

            return dice.Shows(die) ? PrepResult.Ok : PrepResult.EmptyCard;
        }

        /// <summary>A claim uses up the roll and the dice are thrown again; a triple's claim keeps the roll and throws all 3 again.</summary>
        private void UseClaimedRoll()
        {
            if (dice.IsTriple)
            {
                dice.ThrowAll(Act);
            }
            else
            {
                dice.UseRoll(Act);
            }
        }

        /// <summary>The unit type of every unit owned, board and bench, for Echo faces.</summary>
        private IReadOnlyList<CatalogEntry> OwnedUnitTypes()
        {
            return roster.Occupied().ConvertAll(owned => owned.Unit.Entry);
        }

        /// <summary>The gold a claim pays: a Gold face's, more in a combo, and Lucky Pairs' for any die of a pair.</summary>
        private int ClaimGold(FaceKind kind, DiceCombo combo)
        {
            int gold = combo == DiceCombo.Pair ? bonuses.PairClaimGold : 0;
            if (kind == FaceKind.Gold)
            {
                gold += bonuses.GoldFaceGold + (combo != DiceCombo.None ? RunRules.GOLD_FACE_COMBO_GOLD : 0);
            }

            return gold;
        }

        /// <summary>A claimed Gear face: one random normal piece to the Armory, or in a combo a pick of <see cref="RunRules.GEAR_PICK_PIECES"/> (none when the run has no normal pieces).</summary>
        private void ClaimGear(bool inCombo)
        {
            List<GearCatalogEntry> pieces = RandomPicks.Draw(gearCatalog.OfKind(GearKind.Normal), inCombo ? RunRules.GEAR_PICK_PIECES : 1, random);
            if (inCombo)
            {
                gearPick = pieces.ConvertAll(entry => entry.Owned).ToArray();
            }
            else if (pieces.Count > 0)
            {
                armory.Add(pieces[0].Owned);
            }

            NotifyChanged();
        }

        private void RaiseIfThrown()
        {
            if (dice.RollsLeft > 0)
            {
                OnDiceThrown?.Invoke();
            }
        }
    }
}
