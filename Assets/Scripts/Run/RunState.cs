using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// One Act run: the map and where the player stands on it, hearts, the prep state, and what each stop asks of the
    /// player. The screens read <see cref="Phase"/> to know which one to show and call the actions for it; every action
    /// returns a <see cref="RunResult"/> (nothing changes unless it is Ok). All randomness comes from the run's seed, so
    /// the same seed and the same actions always give the same map, groups, events, offers and shops, also across a
    /// <see cref="Save"/> and <see cref="Load"/>.
    /// </summary>
    public sealed class RunState
    {
        private readonly RunContent content;
        private readonly SeededRandom rewardRandom;
        private readonly OfferRoller offerRoller;
        private UnitOffer[] offers = Array.Empty<UnitOffer>();
        private List<FallenUnit> fallen = new List<FallenUnit>();
        private StopId? position;
        private List<StopId> path = new List<StopId>();

        /// <summary>Whether a Fallen step has ended in this run: only the first one, after a loss or a boss draw, brings units back healthy.</summary>
        private bool hadFallenStep;

        private RunState(RunContent content, int seed, ActMap map, PrepState prep, SeededRandom rewardRandom)
        {
            this.content = content;
            this.rewardRandom = rewardRandom;
            Seed = seed;
            Map = map;
            Prep = prep;
            offerRoller = new OfferRoller(content.Units, prep.Classes);
        }

        /// <summary>Raised after every successful action; <see cref="Version"/> goes up with it.</summary>
        public event Action OnChanged;

        /// <summary>
        /// Raised when the game should save the run (<see cref="Save"/>): on arriving at a stop, which for a fight is the
        /// start of its prep with the shop already rolled, after each fight that did not end the run, and on the Fallen step
        /// after every choice, so quitting there resumes with the choices made. Not raised when the run ends: delete the
        /// save then.
        /// </summary>
        public event Action OnSavePoint;

        public int Version { get; private set; }
        public int Seed { get; }
        public ActMap Map { get; }

        /// <summary>The prep state: gold, shop, bench, board, party level. The screens use it directly for prep actions.</summary>
        public PrepState Prep { get; }

        public RunStatus Status { get; private set; }
        public RunPhase Phase { get; private set; }

        /// <summary>The hearts left: they heal Wounded units and bring back units that died. There is no cap, and running out never ends the run.</summary>
        public int Hearts { get; private set; } = RunRules.STARTING_HEARTS;

        /// <summary>The stop the player is on, or null before the first move.</summary>
        public StopId? Position => position;

        /// <summary>The stops the player has moved to, in order, the current one last (empty before the first move).</summary>
        public IReadOnlyList<StopId> Path => path;

        public MapStop CurrentStop => position.HasValue ? Map.Stop(position.Value) : null;

        /// <summary>The highest floor the player has moved to (0 before the first move).</summary>
        public int FloorReached { get; private set; }

        public int FightsWon { get; private set; }
        public int FightsLost { get; private set; }
        public int FightsDrawn { get; private set; }

        /// <summary>While choosing a stop: the stops the player can move to (every stop of floor 1 at the start, else the linked stops).</summary>
        public IReadOnlyList<StopId> Choices
        {
            get
            {
                if (Phase != RunPhase.ChooseStop)
                {
                    return Array.Empty<StopId>();
                }

                if (position.HasValue)
                {
                    return CurrentStop.Links;
                }

                var first = new List<StopId>();
                for (int i = 0; i < Map.Floor(1).Count; i++)
                {
                    first.Add(new StopId(1, i));
                }

                return first;
            }
        }

        /// <summary>During prep and the Fallen step: the enemy group of the fight. Null in any other phase.</summary>
        public EnemyGroup CurrentGroup => Phase == RunPhase.Prep || Phase == RunPhase.Fallen ? content.Groups.Find(CurrentStop.GroupId) : null;

        /// <summary>The seed to simulate the next fight with; it differs for every fight of the run, boss retries and draws included.</summary>
        public int FightSeed => RunSeeds.Fight(Seed, FightsWon + FightsLost + FightsDrawn);

        /// <summary>At an elite reward or the merchant: the units on offer. A slot the player has taken is null.</summary>
        public IReadOnlyList<UnitOffer> Offers => offers;

        /// <summary>At the Fallen step: the units that died, in the order of their slots, each with the choice made so far. Empty in any other phase.</summary>
        public IReadOnlyList<FallenUnit> Fallen => fallen;

        /// <summary>At an event stop: the event. Null in any other phase.</summary>
        public EventDefinition CurrentEvent => Phase == RunPhase.Event ? content.Events.Find(CurrentStop.EventId) : null;

        /// <summary>Starts a run: a new map from the seed, 10 hearts, the mode's starting gold and the player standing before floor 1.</summary>
        public static RunState Start(RunContent content, int seed, RunMode mode = RunMode.Shop)
        {
            ActMap map = ActMapGenerator.Generate(seed, content);
            var prep = new PrepState(content.Units, seed, RunRules.StartingGold(mode), mode);
            return new RunState(content, seed, map, prep, new SeededRandom(RunSeeds.Rewards(seed)));
        }

        /// <summary>
        /// Rebuilds a run from <see cref="Save"/>. It needs the same content (units, groups, events) the run was made
        /// with, and refuses a save that does not fit it with a <see cref="RunSaveException"/>.
        /// </summary>
        public static RunState Load(RunContent content, RunSaveData data)
        {
            RunSaveException.Require(data != null, "There is no save to load.");
            bool versionFits = data.version >= RunRules.MIN_SUPPORTED_SAVE_VERSION && data.version <= RunRules.SAVE_VERSION;
            RunSaveException.Require(versionFits, "The save has version " + data.version + ", not " + RunRules.MIN_SUPPORTED_SAVE_VERSION + " to " + RunRules.SAVE_VERSION + ".");
            ActMap map = ActMap.FromSave(data.map);
            RunSaveCodec.CheckContent(map, content);
            PrepState prep = PrepState.Restore(content.Units, data.prep);
            var run = new RunState(content, data.seed, map, prep, SeededRandom.FromState(data.rewardRandomState));
            run.ReadProgress(data);
            return run;
        }

        public RunSaveData Save()
        {
            return new RunSaveData
            {
                version = RunRules.SAVE_VERSION,
                seed = Seed,
                map = Map.ToSave(),
                prep = Prep.Save(),
                rewardRandomState = rewardRandom.State,
                positionFloor = position?.Floor ?? 0,
                positionIndex = position?.Index ?? 0,
                pathFloors = RunSaveCodec.WritePathFloors(path),
                pathIndices = RunSaveCodec.WritePathIndices(path),
                phase = Phase,
                status = Status,
                hearts = Hearts,
                floorReached = FloorReached,
                fightsWon = FightsWon,
                fightsLost = FightsLost,
                fightsDrawn = FightsDrawn,
                hadFallenStep = hadFallenStep,
                offers = RunSaveCodec.WriteOffers(offers),
                fallen = RunSaveCodec.WriteFallen(fallen),
            };
        }

        /// <summary>Moves to one of <see cref="Choices"/>.</summary>
        public RunResult MoveTo(StopId stop)
        {
            if (Phase != RunPhase.ChooseStop)
            {
                return RunResult.WrongPhase;
            }

            foreach (StopId choice in Choices)
            {
                if (choice == stop)
                {
                    Arrive(stop);
                    return RunResult.Ok;
                }
            }

            return RunResult.NotLinked;
        }

        /// <summary>
        /// Ends the fight of the current stop with the player's result and the board slots of the units that fell. It pays
        /// <see cref="RunRules.FightGold(int, FightOutcome, bool)"/> (nothing for a loss or a draw at the boss), clears the
        /// wound of every unit that fought (it fought once), and completes the fight in the prep state (party and unit XP
        /// and a shop refresh). The fallen are Wounded after a win or a draw; after a loss (and a draw at the boss, which
        /// counts as one) they die and wait on the Fallen step, and only the survivors get unit XP now. Then: the boss won
        /// ends the run Won; after a loss that left dead units the phase is <see cref="RunPhase.Fallen"/>; after an elite
        /// win the player picks a reward; after a boss loss or draw the player preps for the boss again; after any other
        /// fight the player is back on the map.
        /// </summary>
        /// <param name="fallen">The board slots of the player's units that fell, each once. Null for none.</param>
        /// <param name="pickpocketGold">The gold the player's Cutpurses stole (<see cref="FightPickpocket.GoldOf"/>); it is paid with the income, and not at all after an unbeaten boss.</param>
        public RunResult ResolveFight(FightOutcome outcome, IReadOnlyCollection<Slot> fallen = null, int pickpocketGold = 0)
        {
            if (Phase != RunPhase.Prep)
            {
                return RunResult.WrongPhase;
            }

            RunResult check = CheckFallenSlots(fallen);
            if (check != RunResult.Ok)
            {
                return check;
            }

            MapStop stop = CurrentStop;
            bool isBoss = stop.Type == StopType.Boss;
            bool isLoss = outcome == FightOutcome.Loss || (isBoss && outcome == FightOutcome.Draw);
            Prep.AddGold(RunRules.FightPay(stop.Id.Floor, outcome, isBoss, pickpocketGold, Prep.Mode));
            RecordOutcome(outcome);
            HealFighters();
            List<FallenUnit> dead = ApplyFallen(fallen, isLoss);
            Prep.CompleteFight(outcome, grantRolls: !(isBoss && outcome != FightOutcome.Win));

            if (isBoss && outcome == FightOutcome.Win)
            {
                Finish(RunStatus.Won);
                return RunResult.Ok;
            }

            if (dead.Count > 0)
            {
                this.fallen = dead;
                Phase = RunPhase.Fallen;
            }
            else
            {
                AfterFight(stop, outcome);
            }

            Changed();
            OnSavePoint?.Invoke();
            return RunResult.Ok;
        }

        /// <summary>Whether the Fallen step can be confirmed: Ok, or why not (<see cref="RunResult.FallenUndecided"/> while a unit has no choice yet).</summary>
        public RunResult CheckConfirmFallen()
        {
            if (Phase != RunPhase.Fallen)
            {
                return RunResult.WrongPhase;
            }

            foreach (FallenUnit unit in fallen)
            {
                if (unit.Choice == FallenChoice.Undecided)
                {
                    return RunResult.FallenUndecided;
                }
            }

            return RunResult.Ok;
        }

        /// <summary>Whether a fallen unit (by its index in <see cref="Fallen"/>) can be brought back: Ok, or why not. Changes nothing.</summary>
        public RunResult CheckBringBack(int index)
        {
            if (Phase != RunPhase.Fallen)
            {
                return RunResult.WrongPhase;
            }

            if (index < 0 || index >= fallen.Count)
            {
                return RunResult.InvalidIndex;
            }

            FallenUnit unit = fallen[index];
            return unit.Choice != FallenChoice.BringBack && Hearts < unit.Cost ? RunResult.NotEnoughHearts : RunResult.Ok;
        }

        /// <summary>
        /// Chooses to bring a fallen unit back: it costs <see cref="FallenUnit.Cost"/> hearts now and it returns healthy after
        /// the run's first loss, or Wounded after later losses.
        /// A unit already chosen to come back stays as it is; one chosen to be let go can still be
        /// brought back until the step is confirmed.
        /// </summary>
        public RunResult BringBack(int index)
        {
            RunResult check = CheckBringBack(index);
            if (check != RunResult.Ok)
            {
                return check;
            }

            FallenUnit unit = fallen[index];
            if (unit.Choice != FallenChoice.BringBack)
            {
                Hearts -= unit.Cost;
                unit.Choice = FallenChoice.BringBack;
                Changed();
                OnSavePoint?.Invoke();
            }

            return RunResult.Ok;
        }

        /// <summary>Chooses to let a fallen unit go. A unit chosen to come back gets its hearts back; the choice can still change until the step is confirmed.</summary>
        public RunResult LetGo(int index)
        {
            if (Phase != RunPhase.Fallen)
            {
                return RunResult.WrongPhase;
            }

            if (index < 0 || index >= fallen.Count)
            {
                return RunResult.InvalidIndex;
            }

            FallenUnit unit = fallen[index];
            if (unit.Choice != FallenChoice.LetGo)
            {
                if (unit.Choice == FallenChoice.BringBack)
                {
                    Hearts += unit.Cost;
                }

                unit.Choice = FallenChoice.LetGo;
                Changed();
                OnSavePoint?.Invoke();
            }

            return RunResult.Ok;
        }

        /// <summary>
        /// Ends the Fallen step once every unit has a choice. Units brought back after the first loss return healthy;
        /// later revivals return Wounded. All keep the XP of the fight. Units let go are gone. With no unit left on the board or bench the run is
        /// lost. Otherwise the player preps for the boss again (after a boss loss) or is back on the map.
        /// </summary>
        public RunResult ConfirmFallen()
        {
            RunResult check = CheckConfirmFallen();
            if (check != RunResult.Ok)
            {
                return check;
            }

            bool isFirstLoss = !hadFallenStep;
            hadFallenStep = true;
            foreach (FallenUnit unit in fallen)
            {
                if (unit.Choice == FallenChoice.BringBack)
                {
                    if (isFirstLoss)
                    {
                        unit.Unit.Heal();
                    }
                    else
                    {
                        unit.Unit.Wound();
                    }

                    unit.Unit.AddXp(RunRules.FIGHT_UNIT_XP);
                    Prep.Roster.Place(unit.Slot, unit.Unit);
                }
            }

            fallen = new List<FallenUnit>();
            Prep.NotifyUnitsChanged();
            if (Prep.Roster.IsEmpty)
            {
                Finish(RunStatus.Lost);
                return RunResult.Ok;
            }

            Phase = CurrentStop.Type == StopType.Boss ? RunPhase.Prep : RunPhase.ChooseStop;
            Changed();
            OnSavePoint?.Invoke();
            return RunResult.Ok;
        }

        /// <summary>Whether the unit in a slot can be healed now: Ok, or why not. Changes nothing.</summary>
        public RunResult CheckHeal(Slot slot)
        {
            if (Phase != RunPhase.Prep)
            {
                return RunResult.WrongPhase;
            }

            OwnedUnit unit = Prep.Roster.Get(slot);
            if (unit == null)
            {
                return RunResult.EmptySlot;
            }

            if (!unit.IsWounded)
            {
                return RunResult.NotWounded;
            }

            return Hearts < RunRules.HEAL_COST ? RunResult.NotEnoughHearts : RunResult.Ok;
        }

        /// <summary>During prep: heals a Wounded unit (on the bench or the board) for <see cref="RunRules.HEAL_COST"/> heart.</summary>
        public RunResult HealUnit(Slot slot)
        {
            RunResult check = CheckHeal(slot);
            if (check != RunResult.Ok)
            {
                return check;
            }

            Hearts -= RunRules.HEAL_COST;
            Prep.Roster.Get(slot).Heal();
            Prep.NotifyUnitsChanged();
            Changed();
            return RunResult.Ok;
        }

        /// <summary>
        /// Takes an offered unit. At an elite reward it is free and ends the reward; at the merchant it costs the offer's
        /// price and the player may keep buying. A unit needs a free bench slot.
        /// </summary>
        public RunResult TakeOffer(int offerIndex)
        {
            if (Phase != RunPhase.EliteReward && Phase != RunPhase.Merchant)
            {
                return RunResult.WrongPhase;
            }

            if (offerIndex < 0 || offerIndex >= offers.Length)
            {
                return RunResult.InvalidIndex;
            }

            UnitOffer offer = offers[offerIndex];
            if (offer == null)
            {
                return RunResult.AlreadyTaken;
            }

            PrepResult result = Prep.AcquireUnit(offer.Entry, offer.Rank, offer.Price);
            if (result != PrepResult.Ok)
            {
                return ToRunResult(result);
            }

            offers[offerIndex] = null;
            if (Phase == RunPhase.EliteReward)
            {
                Leave();
            }
            else
            {
                Changed();
            }

            return RunResult.Ok;
        }

        /// <summary>Takes nothing from an elite reward and returns to the map.</summary>
        public RunResult SkipReward()
        {
            return LeaveWhen(RunPhase.EliteReward);
        }

        /// <summary>Leaves the merchant and returns to the map.</summary>
        public RunResult LeaveMerchant()
        {
            return LeaveWhen(RunPhase.Merchant);
        }

        /// <summary>Whether an event choice can be taken: Ok, or why not (it costs hearts or gold the player lacks, or gives a unit with a full bench).</summary>
        public RunResult CheckEventChoice(int choiceIndex)
        {
            EventDefinition current = CurrentEvent;
            if (current == null)
            {
                return RunResult.WrongPhase;
            }

            if (choiceIndex < 0 || choiceIndex >= current.Choices.Count)
            {
                return RunResult.InvalidIndex;
            }

            EventChoice choice = current.Choices[choiceIndex];
            if (Hearts + choice.HeartsChange < 0)
            {
                return RunResult.NotEnoughHearts;
            }

            if (Prep.Gold + choice.GoldChange < 0)
            {
                return RunResult.NotEnoughGold;
            }

            return choice.UnitRank > 0 && !Prep.Roster.HasFreeBenchSlot ? RunResult.BenchFull : RunResult.Ok;
        }

        /// <summary>Takes an event choice: its gold and hearts changes, XP and random unit, then back to the map.</summary>
        public RunResult ChooseEvent(int choiceIndex)
        {
            RunResult check = CheckEventChoice(choiceIndex);
            if (check != RunResult.Ok)
            {
                return check;
            }

            EventChoice choice = CurrentEvent.Choices[choiceIndex];
            if (choice.GoldChange > 0)
            {
                Prep.AddGold(choice.GoldChange);
            }
            else if (choice.GoldChange < 0)
            {
                Prep.SpendGold(-choice.GoldChange);
            }

            Hearts += choice.HeartsChange;
            foreach (EventEffect effect in choice.Effects)
            {
                if (effect.Kind == EventEffectKind.Xp)
                {
                    Prep.AddXp(effect.Amount);
                }
                else if (effect.Kind == EventEffectKind.RandomUnit)
                {
                    GiveRandomUnit(effect.Amount);
                }
            }

            Leave();
            return RunResult.Ok;
        }

        /// <summary>At a camp: restore <see cref="RunRules.CAMP_HEARTS"/> hearts.</summary>
        public RunResult CampRest()
        {
            if (Phase != RunPhase.Camp)
            {
                return RunResult.WrongPhase;
            }

            Hearts += RunRules.CAMP_HEARTS;
            Leave();
            return RunResult.Ok;
        }

        /// <summary>At a camp: take party XP instead.</summary>
        public RunResult CampTrain()
        {
            if (Phase != RunPhase.Camp)
            {
                return RunResult.WrongPhase;
            }

            Prep.AddXp(RunRules.CAMP_XP);
            Leave();
            return RunResult.Ok;
        }

        /// <summary>
        /// At a Dice run's camp: carve two different faces of the Recruit dice (0 to 17) into one of the run's classes for
        /// good. Neither face may be that class already. It shows from the next prep.
        /// </summary>
        public RunResult CampCarve(UnitClass unitClass, int faceA, int faceB)
        {
            if (Phase != RunPhase.Camp)
            {
                return RunResult.WrongPhase;
            }

            if (Prep.Mode != RunMode.Dice)
            {
                return RunResult.WrongMode;
            }

            if (!IsRunClass(unitClass) || !Prep.Dice.CanCarve(unitClass, faceA, faceB))
            {
                return RunResult.InvalidChoice;
            }

            Prep.Dice.Carve(unitClass, faceA, faceB, Prep.Party.Level);
            Prep.NotifyUnitsChanged();
            Leave();
            return RunResult.Ok;
        }

        /// <summary>Whether a camp can carve faces into this class: a Dice run, one of the run's classes, and at least <see cref="RunRules.CARVE_FACES"/> faces of another class.</summary>
        public bool CanCarve(UnitClass unitClass)
        {
            return Prep.Mode == RunMode.Dice && IsRunClass(unitClass) && Prep.Dice.CanTakeCarve(unitClass);
        }

        /// <summary>The player gives the run up: it ends as a defeat, the same way losing every unit does. Does nothing once the run is over.</summary>
        public void Abandon()
        {
            if (Phase != RunPhase.Over)
            {
                Finish(RunStatus.Lost);
            }
        }

        private void ReadProgress(RunSaveData data)
        {
            RunSaveCodec.CheckProgress(Map, data);
            Status = data.status;
            Phase = data.phase;
            Hearts = data.hearts;
            FloorReached = data.floorReached;
            FightsWon = data.fightsWon;
            FightsLost = data.fightsLost;
            FightsDrawn = data.fightsDrawn;
            hadFallenStep = data.hadFallenStep;
            position = data.positionFloor == 0 ? (StopId?)null : new StopId(data.positionFloor, data.positionIndex);
            path = RunSaveCodec.ReadPath(Map, data);
            offers = RunSaveCodec.ReadOffers(content, data);
            fallen = RunSaveCodec.ReadFallen(content, data, Prep.Roster);
        }

        private void Arrive(StopId id)
        {
            position = id;
            path.Add(id);
            FloorReached = Math.Max(FloorReached, id.Floor);
            switch (Map.Stop(id).Type)
            {
                case StopType.Merchant:
                    Phase = RunPhase.Merchant;
                    int recruitRank = RunRules.RecruitRankAtPartyLevel(Prep.Party.Level);
                    offers = offerRoller.MerchantOffers(rewardRandom, recruitRank, Prep.Mode);
                    break;
                case StopType.Event:
                    Phase = RunPhase.Event;
                    break;
                case StopType.Camp:
                    Phase = RunPhase.Camp;
                    break;
                default:
                    Phase = RunPhase.Prep;
                    break;
            }

            Changed();
            OnSavePoint?.Invoke();
        }

        private void RecordOutcome(FightOutcome outcome)
        {
            switch (outcome)
            {
                case FightOutcome.Win:
                    FightsWon++;
                    break;
                case FightOutcome.Loss:
                    FightsLost++;
                    break;
                default:
                    FightsDrawn++;
                    break;
            }
        }

        /// <summary>Every unit on the board fought, so a wound it had is gone (a unit that falls again is Wounded again right after).</summary>
        private void HealFighters()
        {
            foreach ((Slot slot, OwnedUnit unit) in Prep.Roster.Occupied())
            {
                if (!slot.IsBench)
                {
                    unit.Heal();
                }
            }
        }

        /// <summary>Wounds the fallen after a win or a draw; after a loss takes them off the board and returns them for the Fallen step.</summary>
        private List<FallenUnit> ApplyFallen(IReadOnlyCollection<Slot> slots, bool isLoss)
        {
            var dead = new List<FallenUnit>();
            if (slots == null)
            {
                return dead;
            }

            foreach (Slot slot in slots)
            {
                OwnedUnit unit = Prep.Roster.Get(slot);
                if (!isLoss)
                {
                    unit.Wound();
                    continue;
                }

                Prep.Roster.Remove(slot);
                dead.Add(new FallenUnit(slot, unit));
            }

            return dead;
        }

        /// <summary>Slots of fallen units must be board slots with a unit, each named once.</summary>
        private RunResult CheckFallenSlots(IReadOnlyCollection<Slot> slots)
        {
            if (slots == null)
            {
                return RunResult.Ok;
            }

            var seen = new List<Slot>();
            foreach (Slot slot in slots)
            {
                if (slot.IsBench || seen.Contains(slot))
                {
                    return RunResult.InvalidIndex;
                }

                if (Prep.Roster.Get(slot) == null)
                {
                    return RunResult.EmptySlot;
                }

                seen.Add(slot);
            }

            return RunResult.Ok;
        }

        /// <summary>Where the run goes after a fight that left nobody to bring back or let go.</summary>
        private void AfterFight(MapStop stop, FightOutcome outcome)
        {
            if (stop.Type == StopType.Elite && outcome == FightOutcome.Win)
            {
                offers = offerRoller.EliteOffers(rewardRandom, RunRules.RecruitRankAtPartyLevel(Prep.Party.Level));
                Phase = RunPhase.EliteReward;
            }
            else if (stop.Type != StopType.Boss)
            {
                Phase = RunPhase.ChooseStop;
            }
        }

        private void GiveRandomUnit(int rank)
        {
            CatalogEntry unit = offerRoller.RandomUnit(rewardRandom);
            if (unit != null)
            {
                int recruitRank = RunRules.RewardRecruitRank(rank, Prep.Party.Level);
                Prep.AcquireUnit(unit, recruitRank, 0);
            }
        }

        private RunResult LeaveWhen(RunPhase phase)
        {
            if (Phase != phase)
            {
                return RunResult.WrongPhase;
            }

            Leave();
            return RunResult.Ok;
        }

        private bool IsRunClass(UnitClass unitClass)
        {
            foreach (UnitClass runClass in Prep.Classes)
            {
                if (runClass == unitClass)
                {
                    return true;
                }
            }

            return false;
        }

        private void Leave()
        {
            Phase = RunPhase.ChooseStop;
            offers = Array.Empty<UnitOffer>();
            Changed();
        }

        private void Finish(RunStatus status)
        {
            Status = status;
            Phase = RunPhase.Over;
            offers = Array.Empty<UnitOffer>();
            fallen = new List<FallenUnit>();
            Changed();
        }

        private void Changed()
        {
            Version++;
            OnChanged?.Invoke();
        }

        private static RunResult ToRunResult(PrepResult result)
        {
            switch (result)
            {
                case PrepResult.NotEnoughGold:
                    return RunResult.NotEnoughGold;
                case PrepResult.BenchFull:
                    return RunResult.BenchFull;
                default:
                    throw new InvalidOperationException("A unit could not be taken in: " + result + ".");
            }
        }
    }
}
