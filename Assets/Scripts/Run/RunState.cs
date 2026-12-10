using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// One Act run: the map and where the player stands on it, hearts, the prep state, and what each stop asks of the
    /// player. The screens read <see cref="Phase"/> to know which one to show and call the actions for it; every action
    /// returns a <see cref="RunResult"/> (nothing changes unless it is Ok). All randomness comes from the run's seed, so
    /// the same seed and the same actions always give the same map, groups, events, offers and throws, also across a
    /// <see cref="Save"/> and <see cref="Load"/>.
    /// </summary>
    public sealed class RunState
    {
        private readonly RunContent content;
        private readonly SeededRandom rewardRandom;
        private readonly OfferRoller offerRoller;
        private GearOffer[] offers = Array.Empty<GearOffer>();
        private FaceOffer[] faceOffers = Array.Empty<FaceOffer>();

        /// <summary>The face card being placed: a <see cref="faceOffers"/> index at an elite reward or the merchant, an event choice index at an event; null when none is.</summary>
        private int? facePlacement;

        /// <summary>The Gilded faces Gilded Path still has to place on the map; while any are left, the player can't move on.</summary>
        private int gildedPathLeft;
        private List<FallenUnit> fallen = new List<FallenUnit>();
        private StopId? position;
        private List<StopId> path = new List<StopId>();
        private LeaderKind[] leaderOffers = Array.Empty<LeaderKind>();
        private CatalogEntry[] captainOffers = Array.Empty<CatalogEntry>();
        private BoonKind[] boonOffers = Array.Empty<BoonKind>();
        private bool boonRerollUsed;
        private List<CampChoice> campChoices = new List<CampChoice>();

        /// <summary>Whether an elite has been won: the first elite win makes the second boon pick due.</summary>
        private bool eliteWon;

        /// <summary>On the Fallen step: whether the fight was won, so confirming goes on like a win (else the stop is fought again).</summary>
        private bool fallenAfterWin;

        private RunState(RunContent content, int seed, ActMap map, PrepState prep, SeededRandom rewardRandom)
        {
            this.content = content;
            this.rewardRandom = rewardRandom;
            Seed = seed;
            Map = map;
            Prep = prep;
            offerRoller = new OfferRoller(content.Units, prep.Classes, content.Gear);
            prep.OnUnitReleased += RefundHearts;
        }

        /// <summary>Raised after every successful action; <see cref="Version"/> goes up with it.</summary>
        public event Action OnChanged;

        /// <summary>
        /// Raised when the game should save the run (<see cref="Save"/>): on arriving at a stop, which for a fight is the
        /// start of its prep with the dice already thrown, after each fight that did not end the run, and on the Fallen step
        /// after every choice, so quitting there resumes with the choices made. Not raised when the run ends: delete the
        /// save then.
        /// </summary>
        public event Action OnSavePoint;

        public int Version { get; private set; }
        public int Seed { get; }
        public ActMap Map { get; }

        /// <summary>The prep state: gold, Recruit dice, bench, board, party level. The screens use it directly for prep actions.</summary>
        public PrepState Prep { get; }

        public RunStatus Status { get; private set; }
        public RunPhase Phase { get; private set; }

        /// <summary>The hearts left: every unit that falls in a fight costs its worth (<see cref="RunBonuses.HeartCost"/>), and releasing a unit gives it back. There is no cap, and running out never ends the run by itself.</summary>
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

        /// <summary>The seed to simulate the next fight with; it differs for every fight of the run, retries included.</summary>
        public int FightSeed => RunSeeds.Fight(Seed, FightsWon + FightsLost);

        /// <summary>At an elite reward or the merchant: the gear on offer. A slot the player has taken is null.</summary>
        public IReadOnlyList<GearOffer> Offers => offers;

        /// <summary>The special face cards on offer at an elite reward or the merchant (empty otherwise); a card already taken is null.</summary>
        public IReadOnlyList<FaceOffer> FaceOffers => faceOffers;

        /// <summary>
        /// The kind of the face being placed (<see cref="PlaceFace"/>, or <see cref="CancelFacePlacement"/> for a face card),
        /// or null when none is. Gilded Path's faces are Gilded, placed on the map right after the boon is taken.
        /// </summary>
        public FaceKind? PlacingFace => gildedPathLeft > 0 ? FaceKind.Gilded
            : facePlacement.HasValue ? PlacingFaceOf(facePlacement.Value) : (FaceKind?)null;

        /// <summary>The Gilded faces Gilded Path still has to place (0 when none): the player picks a Class face for each before moving on.</summary>
        public int GildedPathLeft => gildedPathLeft;

        /// <summary>At the Fallen step: the units that died, in the order of their slots, each with the choice made so far. Empty in any other phase.</summary>
        public IReadOnlyList<FallenUnit> Fallen => fallen;

        /// <summary>At an event stop: the event. Null in any other phase.</summary>
        public EventDefinition CurrentEvent => Phase == RunPhase.Event ? content.Events.Find(CurrentStop.EventId) : null;

        /// <summary>At the leader pick, before a leader is chosen: the <see cref="RunRules.LEADER_OFFERS"/> leaders on offer. Empty otherwise.</summary>
        public IReadOnlyList<LeaderKind> LeaderOffers => leaderOffers;

        /// <summary>At the leader pick after choosing the Captain: the tier 2 units on offer, each of a different run class. Empty otherwise.</summary>
        public IReadOnlyList<CatalogEntry> CaptainOffers => captainOffers;

        /// <summary>Whether the leader pick waits for the Banner-Bearer's carve (<see cref="BannerCarve"/>).</summary>
        public bool IsBannerCarvePending => Phase == RunPhase.LeaderPick && Prep.Bonuses.Leader == LeaderKind.BannerBearer;

        /// <summary>At a boon pick: the boons on offer. Empty otherwise.</summary>
        public IReadOnlyList<BoonKind> BoonOffers => boonOffers;

        /// <summary>Whether the boon pick's one free reroll is still there.</summary>
        public bool CanRerollBoons => Phase == RunPhase.BoonPick && !boonRerollUsed;

        /// <summary>At a camp: the choices already made there (one is all a camp gives, two with Long Rest). Empty otherwise.</summary>
        public IReadOnlyList<CampChoice> CampChoicesMade => campChoices;

        /// <summary>
        /// Starts a run: a new map from the seed, <see cref="RunRules.STARTING_HEARTS"/> hearts, the starting gold and the
        /// player standing before floor 1, picking 1 of <see cref="RunRules.LEADER_OFFERS"/> leaders first.
        /// </summary>
        public static RunState Start(RunContent content, int seed, bool tutorial = false)
        {
            tutorial = tutorial && OpeningTutorial.IsAvailable(content);
            ActMap map = ActMapGenerator.Generate(seed, content, tutorial);
            var prep = new PrepState(content.Units, seed, RunRules.StartingGold(), content.Gear,
                tutorial ? content.Units.Find(OpeningTutorial.RECRUIT_ID).Class : (UnitClass?)null);
            if (tutorial)
            {
                prep.AcquireUnit(content.Units.Find(OpeningTutorial.STARTER_ID), 1, 0);
                prep.MoveUnit(Slot.Bench(0), Slot.Board(new Cell(1, SimulationRules.ROWS_PER_TEAM - 1)));
            }

            var run = new RunState(content, seed, map, prep, new SeededRandom(RunSeeds.Rewards(seed)));
            var leaders = (LeaderKind[])Enum.GetValues(typeof(LeaderKind));
            run.leaderOffers = RandomPicks.Draw(leaders, RunRules.LEADER_OFFERS, run.rewardRandom).ToArray();
            run.Phase = RunPhase.LeaderPick;
            return run;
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
            RunBonuses bonuses = RunPicksCodec.ReadBonuses(data);
            PrepState prep = PrepState.Restore(content.Units, data.prep, content.Gear, bonuses);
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
                fallenAfterWin = fallenAfterWin,
                offers = RunSaveCodec.WriteOffers(offers),
                faceOffers = RunSaveCodec.WriteFaceOffers(faceOffers),
                facePlacementOpen = facePlacement.HasValue,
                facePlacementIndex = facePlacement.GetValueOrDefault(),
                gildedPathLeft = gildedPathLeft,
                fallen = RunSaveCodec.WriteFallen(fallen),
                hasLeader = Prep.Bonuses.Leader.HasValue,
                leader = Prep.Bonuses.Leader.GetValueOrDefault(),
                leaderOffers = (LeaderKind[])leaderOffers.Clone(),
                captainOffers = Array.ConvertAll(captainOffers, unit => unit.Id),
                boons = new List<BoonKind>(Prep.Bonuses.Boons).ToArray(),
                boonOffers = (BoonKind[])boonOffers.Clone(),
                boonRerollUsed = boonRerollUsed,
                eliteWon = eliteWon,
                campChoices = campChoices.ToArray(),
            };
        }

        /// <summary>
        /// At the leader pick: takes one of <see cref="LeaderOffers"/> as the run's leader. The Captain then offers its units
        /// and the Banner-Bearer waits for its carve, both still in the leader pick; any other leader goes to the map.
        /// </summary>
        public RunResult ChooseLeader(int index)
        {
            if (Phase != RunPhase.LeaderPick || leaderOffers.Length == 0)
            {
                return RunResult.WrongPhase;
            }

            if (index < 0 || index >= leaderOffers.Length)
            {
                return RunResult.InvalidIndex;
            }

            LeaderKind leader = leaderOffers[index];
            leaderOffers = Array.Empty<LeaderKind>();
            Prep.Bonuses.SetLeader(leader);
            if (leader == LeaderKind.Quartermaster)
            {
                Prep.RefillGearShop();
            }
            else if (leader == LeaderKind.Captain)
            {
                captainOffers = offerRoller.CaptainOffers(rewardRandom);
            }

            if (captainOffers.Length == 0 && leader != LeaderKind.BannerBearer)
            {
                Phase = RunPhase.ChooseStop;
            }

            Changed();
            OnSavePoint?.Invoke();
            return RunResult.Ok;
        }

        /// <summary>At the leader pick with the Captain: takes one of <see cref="CaptainOffers"/> at <see cref="RunRules.CAPTAIN_UNIT_RANK"/>, free, then goes to the map.</summary>
        public RunResult ChooseCaptainUnit(int index)
        {
            if (Phase != RunPhase.LeaderPick || captainOffers.Length == 0)
            {
                return RunResult.WrongPhase;
            }

            if (index < 0 || index >= captainOffers.Length)
            {
                return RunResult.InvalidIndex;
            }

            PrepResult result = Prep.AcquireUnit(captainOffers[index], RunRules.CAPTAIN_UNIT_RANK, 0);
            if (result != PrepResult.Ok)
            {
                return ToRunResult(result);
            }

            captainOffers = Array.Empty<CatalogEntry>();
            Phase = RunPhase.ChooseStop;
            Changed();
            OnSavePoint?.Invoke();
            return RunResult.Ok;
        }

        /// <summary>Whether the Banner-Bearer's carve can take this class: one of the run's classes, with a face of another class on every die.</summary>
        public bool CanBannerCarve(UnitClass unitClass)
        {
            return IsRunClass(unitClass) && Prep.Dice.CanTakeCarveOnEachDie(unitClass);
        }

        /// <summary>
        /// At the leader pick with the Banner-Bearer: carves one face on each die (tray faces 0 to 17, the n-th on die n) into
        /// one of the run's classes for good, free, then goes to the map. The first prep's dice are thrown again so the new
        /// faces count from its first roll.
        /// </summary>
        public RunResult BannerCarve(UnitClass unitClass, IReadOnlyList<int> faces)
        {
            if (!IsBannerCarvePending)
            {
                return RunResult.WrongPhase;
            }

            if (!IsRunClass(unitClass) || !Prep.Dice.CanCarveOnEachDie(unitClass, faces))
            {
                return RunResult.InvalidChoice;
            }

            Prep.Dice.CarveOnEachDie(unitClass, faces, Prep.Party.Level);
            Prep.NotifyUnitsChanged();
            Phase = RunPhase.ChooseStop;
            Changed();
            OnSavePoint?.Invoke();
            return RunResult.Ok;
        }

        /// <summary>At a boon pick: the one free reroll, which offers new boons (none of the current ones while the pool has enough others).</summary>
        public RunResult RerollBoons()
        {
            if (Phase != RunPhase.BoonPick)
            {
                return RunResult.WrongPhase;
            }

            if (boonRerollUsed)
            {
                return RunResult.RerollUsed;
            }

            boonOffers = BoonPicks.Offer(Prep.Bonuses, Prep.Dice, rewardRandom, boonOffers);
            boonRerollUsed = true;
            Changed();
            OnSavePoint?.Invoke();
            return RunResult.Ok;
        }

        /// <summary>
        /// At a boon pick: takes one of <see cref="BoonOffers"/> for the rest of the run, then goes on choosing the next stop.
        /// Gilded Path first asks for its Gilded faces (<see cref="GildedPathLeft"/>, one per Class face the tray has, up to
        /// <see cref="RunRules.GILDED_PATH_FACES"/>).
        /// </summary>
        public RunResult ChooseBoon(int index)
        {
            if (Phase != RunPhase.BoonPick)
            {
                return RunResult.WrongPhase;
            }

            if (index < 0 || index >= boonOffers.Length)
            {
                return RunResult.InvalidIndex;
            }

            BoonKind boon = boonOffers[index];
            Prep.Bonuses.AddBoon(boon);
            if (boon == BoonKind.GildedPath)
            {
                gildedPathLeft = Math.Min(RunRules.GILDED_PATH_FACES, Prep.Dice.CountFaces(FaceKind.Class));
            }

            boonOffers = Array.Empty<BoonKind>();
            boonRerollUsed = false;
            Prep.NotifyUnitsChanged();
            Phase = RunPhase.ChooseStop;
            Changed();
            OnSavePoint?.Invoke();
            return RunResult.Ok;
        }

        /// <summary>Moves to one of <see cref="Choices"/>; refused while Gilded Path's faces wait to be placed.</summary>
        public RunResult MoveTo(StopId stop)
        {
            if (Phase != RunPhase.ChooseStop)
            {
                return RunResult.WrongPhase;
            }

            if (gildedPathLeft > 0)
            {
                return RunResult.FacePlacementOpen;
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
        /// Saves a change to the party made on the map: called after the player equips, moves or takes off gear, trains or
        /// releases a unit through <see cref="Prep"/> while picking the next stop, so the change is saved
        /// (<see cref="OnSavePoint"/>). Refused anywhere but on the map.
        /// </summary>
        public RunResult CommitPartyChanges()
        {
            if (Phase != RunPhase.ChooseStop)
            {
                return RunResult.WrongPhase;
            }

            Changed();
            OnSavePoint?.Invoke();
            return RunResult.Ok;
        }

        /// <summary>
        /// Ends the fight of the current stop with the player's result and the board slots of the units that fell. A win pays
        /// <see cref="RunRules.FightPay"/> (and the Treasurer's <see cref="RunBonuses.SavingsGold"/> for the gold held before
        /// it) and completes the fight in the prep state (party and unit XP, the fallen included, and the next prep's rolls).
        /// A loss is a try that gives nothing (<see cref="PrepState.CompleteLostTry"/>) and must be fought again. Then every
        /// unit that fell costs its worth (<see cref="RunBonuses.HeartCost"/>; with Field Medic the first to fall is free and
        /// stays): when the hearts cover them all
        /// they are paid and every unit stays, healthy; otherwise the fallen leave the board and the phase is
        /// <see cref="RunPhase.Fallen"/>, where the player chooses whom to bring back. Without a Fallen step the run goes on at
        /// once: a beaten boss wins the run, a loss preps for the same stop again, an elite win offers its reward, and any
        /// other win returns to the map.
        /// </summary>
        /// <param name="fallen">The board slots of the player's units that fell, each once, in the order they fell (<see cref="FightFallen.SlotsOf"/>; summons are not among them). Null for none.</param>
        /// <param name="pickpocketGold">The gold the player's Cutpurses stole (<see cref="FightPickpocket.GoldOf"/>); it is paid with a win's income.</param>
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

            bool isWin = outcome == FightOutcome.Win;
            if (isWin)
            {
                FightsWon++;
                int savings = Prep.Bonuses.SavingsGold(Prep.Gold);
                Prep.AddGold(RunRules.FightPay(CurrentStop.Id.Floor, outcome, pickpocketGold) + savings);
                Prep.CompleteFight(outcome);
            }
            else
            {
                FightsLost++;
                Prep.CompleteLostTry();
            }

            if (PayForFallen(fallen))
            {
                ContinueAfterFight(isWin);
                return RunResult.Ok;
            }

            fallenAfterWin = isWin;
            Phase = RunPhase.Fallen;
            Changed();
            OnSavePoint?.Invoke();
            return RunResult.Ok;
        }

        /// <summary>
        /// Whether the Fallen step can be confirmed: Ok, or why not (<see cref="RunResult.FallenUndecided"/> while a unit has no
        /// choice yet, <see cref="RunResult.MustBringBack"/> while a unit chosen to be let go could still be paid for with the
        /// hearts left).
        /// </summary>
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

            foreach (FallenUnit unit in fallen)
            {
                if (unit.Choice == FallenChoice.LetGo && unit.Cost <= Hearts)
                {
                    return RunResult.MustBringBack;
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
        /// Chooses to bring a fallen unit back: it costs <see cref="FallenUnit.Cost"/> hearts now and it returns healthy when the
        /// step is confirmed. A unit already chosen to come back stays as it is; one chosen to be let go can still be brought
        /// back until the step is confirmed.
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
        /// Ends the Fallen step once <see cref="CheckConfirmFallen"/> allows it: units brought back return healthy to the slots
        /// they fell from, and units let go are gone for good (their gear goes to the Armory). Then the run goes on as after the fight: with no unit left on
        /// the board or bench after a loss it is lost; otherwise a beaten boss wins it, a loss preps for the same stop again,
        /// an elite win offers its reward and any other win returns to the map.
        /// </summary>
        public RunResult ConfirmFallen()
        {
            RunResult check = CheckConfirmFallen();
            if (check != RunResult.Ok)
            {
                return check;
            }

            foreach (FallenUnit unit in fallen)
            {
                if (unit.Choice == FallenChoice.BringBack)
                {
                    Prep.Roster.Place(unit.Slot, unit.Unit);
                }
                else
                {
                    Prep.StoreGearOf(unit.Unit);
                }
            }

            bool isWin = fallenAfterWin;
            fallen = new List<FallenUnit>();
            fallenAfterWin = false;
            Prep.NotifyUnitsChanged();
            ContinueAfterFight(isWin);
            return RunResult.Ok;
        }

        /// <summary>
        /// Takes an offered piece of gear into the Armory. At an elite reward it is free and ends the reward; at the merchant
        /// it costs the offer's price and the player may keep buying.
        /// </summary>
        public RunResult TakeOffer(int offerIndex)
        {
            if (Phase != RunPhase.EliteReward && Phase != RunPhase.Merchant)
            {
                return RunResult.WrongPhase;
            }

            if (facePlacement.HasValue)
            {
                return RunResult.FacePlacementOpen;
            }

            if (offerIndex < 0 || offerIndex >= offers.Length)
            {
                return RunResult.InvalidIndex;
            }

            GearOffer offer = offers[offerIndex];
            if (offer == null)
            {
                return RunResult.AlreadyTaken;
            }

            PrepResult result = Prep.SpendGold(offer.Price);
            if (result != PrepResult.Ok)
            {
                return ToRunResult(result);
            }

            Prep.AddGear(offer.Piece);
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

        /// <summary>
        /// Takes a face card from an elite reward or the merchant: the face waits to be placed (<see cref="PlacingFace"/>).
        /// Nothing is taken or paid until <see cref="PlaceFace"/>; <see cref="CancelFacePlacement"/> goes back to the cards.
        /// </summary>
        public RunResult TakeFaceOffer(int offerIndex)
        {
            if (Phase != RunPhase.EliteReward && Phase != RunPhase.Merchant)
            {
                return RunResult.WrongPhase;
            }

            if (facePlacement.HasValue)
            {
                return RunResult.FacePlacementOpen;
            }

            if (offerIndex < 0 || offerIndex >= faceOffers.Length)
            {
                return RunResult.InvalidIndex;
            }

            FaceOffer offer = faceOffers[offerIndex];
            if (offer == null)
            {
                return RunResult.AlreadyTaken;
            }

            if (Prep.Gold < offer.Price)
            {
                return RunResult.NotEnoughGold;
            }

            if (!Prep.Dice.HasRoomFor(offer.Kind))
            {
                return RunResult.InvalidChoice;
            }

            facePlacement = offerIndex;
            Changed();
            return RunResult.Ok;
        }

        /// <summary>Whether <see cref="PlaceFace"/> would work on a tray face (0 to 17), and the reason when it would not. Changes nothing.</summary>
        public RunResult CheckPlaceFace(int face)
        {
            FaceKind? kind = PlacingFace;
            if (!kind.HasValue)
            {
                return RunResult.WrongPhase;
            }

            return Prep.Dice.CanPlace(kind.Value, face) ? RunResult.Ok : RunResult.InvalidChoice;
        }

        /// <summary>
        /// Puts the face being placed on a tray face (0 to 17) for good (<see cref="DiceTray.CanPlace"/>), which completes
        /// the take: an elite reward ends, the merchant charges the card's price and stays open, an event's choice applies
        /// its other effects and the event ends. A Gilded Path face counts down <see cref="GildedPathLeft"/>, and the last
        /// one saves the run.
        /// </summary>
        public RunResult PlaceFace(int face)
        {
            RunResult check = CheckPlaceFace(face);
            if (check != RunResult.Ok)
            {
                return check;
            }

            if (gildedPathLeft > 0)
            {
                PlaceGildedPathFace(face);
                return RunResult.Ok;
            }

            int index = facePlacement.Value;
            facePlacement = null;
            Prep.Dice.Place(PlacingFaceOf(index), face, Prep.Party.Level);
            Prep.NotifyUnitsChanged();
            if (Phase == RunPhase.Event)
            {
                ApplyEventChoice(CurrentEvent.Choices[index]);
                Leave();
                return RunResult.Ok;
            }

            Prep.SpendGold(faceOffers[index].Price);
            faceOffers[index] = null;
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

        /// <summary>Backs out of the face card being placed: back to the cards or the event's choices, with nothing taken or paid. Gilded Path's faces can't be backed out of (the boon is taken).</summary>
        public RunResult CancelFacePlacement()
        {
            if (!facePlacement.HasValue)
            {
                return RunResult.WrongPhase;
            }

            facePlacement = null;
            Changed();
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

        /// <summary>
        /// At a blacksmith, or during prep with Field Forge: combines the pieces at two locations (two normal pieces) into one
        /// piece with both buffs, for <see cref="RunRules.COMBINE_COST"/> gold. The new piece takes the first piece's place;
        /// the second piece goes.
        /// </summary>
        public RunResult Combine(GearLocation first, GearLocation second)
        {
            RunResult result = CheckCombine(first, second);
            if (result != RunResult.Ok)
            {
                return result;
            }

            OwnedGear made = BlacksmithRules.CombinationOf(Prep, first, second);
            Prep.SpendGold(RunRules.COMBINE_COST);
            BlacksmithRules.Replace(Prep, first, second, made);
            Changed();
            return RunResult.Ok;
        }

        /// <summary>Whether <see cref="Combine"/> would work, and the reason when it would not. Changes nothing.</summary>
        public RunResult CheckCombine(GearLocation first, GearLocation second)
        {
            bool canCombineHere = Phase == RunPhase.Blacksmith || (Phase == RunPhase.Prep && Prep.Bonuses.CanCombineInPrep);
            return canCombineHere ? BlacksmithRules.CheckCombine(Prep, first, second) : RunResult.WrongPhase;
        }

        /// <summary>
        /// At a blacksmith: gives up the pieces at two locations (any kinds) for one random normal piece, free. The new piece
        /// takes the first piece's place; the second piece goes.
        /// </summary>
        public RunResult Sacrifice(GearLocation first, GearLocation second)
        {
            RunResult result = CheckSacrifice(first, second);
            if (result != RunResult.Ok)
            {
                return result;
            }

            OwnedGear made = offerRoller.RandomNormalGear(rewardRandom).Value;
            BlacksmithRules.Replace(Prep, first, second, made);
            Changed();
            return RunResult.Ok;
        }

        /// <summary>Whether <see cref="Sacrifice"/> would work, and the reason when it would not. Changes nothing.</summary>
        public RunResult CheckSacrifice(GearLocation first, GearLocation second)
        {
            return Phase != RunPhase.Blacksmith ? RunResult.WrongPhase : BlacksmithRules.CheckSacrifice(Prep, first, second);
        }

        /// <summary>The location of every piece the player owns, for the blacksmith: the Armory in order, then the worn gear.</summary>
        public List<GearLocation> GearLocations()
        {
            return BlacksmithRules.AllLocations(Prep);
        }

        /// <summary>The piece at a location, or null when there is none.</summary>
        public OwnedGear? GearAt(GearLocation location)
        {
            return BlacksmithRules.PieceAt(Prep, location);
        }

        /// <summary>At a blacksmith: turns a plain Class face (0 to 17) into a Gilded face of its class for good, for <see cref="RunRules.GILD_COST"/> gold.</summary>
        public RunResult Gild(int face)
        {
            RunResult result = CheckGild(face);
            if (result != RunResult.Ok)
            {
                return result;
            }

            Prep.SpendGold(RunRules.GILD_COST);
            Prep.Dice.Place(FaceKind.Gilded, face, Prep.Party.Level);
            Prep.NotifyUnitsChanged();
            Changed();
            return RunResult.Ok;
        }

        /// <summary>Whether <see cref="Gild"/> would work on a tray face, and the reason when it would not. Changes nothing.</summary>
        public RunResult CheckGild(int face)
        {
            return Phase != RunPhase.Blacksmith ? RunResult.WrongPhase : BlacksmithRules.CheckGild(Prep, face);
        }

        /// <summary>Leaves the blacksmith and returns to the map.</summary>
        public RunResult LeaveBlacksmith()
        {
            return LeaveWhen(RunPhase.Blacksmith);
        }

        /// <summary>Whether an event choice can be taken: Ok, or why not (it costs hearts or gold the player lacks, gives a unit with a full bench, or gives a face the dice have no room for).</summary>
        public RunResult CheckEventChoice(int choiceIndex)
        {
            EventDefinition current = CurrentEvent;
            if (current == null)
            {
                return RunResult.WrongPhase;
            }

            if (facePlacement.HasValue)
            {
                return RunResult.FacePlacementOpen;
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

            if (choice.UnitRank > 0 && !Prep.Roster.HasFreeBenchSlot)
            {
                return RunResult.BenchFull;
            }

            return choice.Face.HasValue && !Prep.Dice.HasRoomFor(choice.Face.Value) ? RunResult.InvalidChoice : RunResult.Ok;
        }

        /// <summary>
        /// Takes an event choice: its gold and hearts changes, XP, random unit and random gear, then back to the map. A choice
        /// that gives a face first opens its placement (<see cref="PlacingFace"/>): the choice applies once the face is placed.
        /// </summary>
        public RunResult ChooseEvent(int choiceIndex)
        {
            RunResult check = CheckEventChoice(choiceIndex);
            if (check != RunResult.Ok)
            {
                return check;
            }

            EventChoice choice = CurrentEvent.Choices[choiceIndex];
            if (choice.Face.HasValue)
            {
                facePlacement = choiceIndex;
                Changed();
                return RunResult.Ok;
            }

            ApplyEventChoice(choice);
            Leave();
            return RunResult.Ok;
        }

        /// <summary>An event choice's gold and hearts changes, XP, random unit and random gear (its face is placed apart).</summary>
        private void ApplyEventChoice(EventChoice choice)
        {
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
                else if (effect.Kind == EventEffectKind.RandomGear)
                {
                    GiveRandomGear();
                }
            }
        }

        /// <summary>
        /// Whether a camp choice can be taken now: Ok, or why not (not at a camp, or already chosen at this camp). A camp gives
        /// <see cref="RunBonuses.CampChoices"/> different choices; the last one leaves it.
        /// </summary>
        public RunResult CheckCampChoice(CampChoice choice)
        {
            if (Phase != RunPhase.Camp)
            {
                return RunResult.WrongPhase;
            }

            return campChoices.Contains(choice) ? RunResult.InvalidChoice : RunResult.Ok;
        }

        /// <summary>At a camp: restore <see cref="RunRules.CAMP_HEARTS"/> hearts.</summary>
        public RunResult CampRest()
        {
            RunResult check = CheckCampChoice(CampChoice.Rest);
            if (check != RunResult.Ok)
            {
                return check;
            }

            Hearts += RunRules.CAMP_HEARTS;
            EndCampChoice(CampChoice.Rest);
            return RunResult.Ok;
        }

        /// <summary>At a camp: take party XP instead.</summary>
        public RunResult CampTrain()
        {
            RunResult check = CheckCampChoice(CampChoice.Train);
            if (check != RunResult.Ok)
            {
                return check;
            }

            Prep.AddXp(RunRules.CAMP_XP);
            EndCampChoice(CampChoice.Train);
            return RunResult.Ok;
        }

        /// <summary>
        /// At a camp: carve two different faces of the Recruit dice (0 to 17) into one of the run's classes for
        /// good. Neither face may be that class already. It shows from the next prep.
        /// </summary>
        public RunResult CampCarve(UnitClass unitClass, int faceA, int faceB)
        {
            RunResult check = CheckCampChoice(CampChoice.Carve);
            if (check != RunResult.Ok)
            {
                return check;
            }

            if (!IsRunClass(unitClass) || !Prep.Dice.CanCarve(unitClass, faceA, faceB))
            {
                return RunResult.InvalidChoice;
            }

            Prep.Dice.Carve(unitClass, faceA, faceB, Prep.Party.Level);
            Prep.NotifyUnitsChanged();
            EndCampChoice(CampChoice.Carve);
            return RunResult.Ok;
        }

        /// <summary>At a camp: give one unit of the party another gear slot, up to <see cref="RunRules.MAX_SLOTS"/>.</summary>
        public RunResult CampForge(Slot unit)
        {
            RunResult check = CheckCampChoice(CampChoice.Forge);
            if (check != RunResult.Ok)
            {
                return check;
            }

            if (Roster.Validate(unit) != PrepResult.Ok)
            {
                return RunResult.InvalidChoice;
            }

            OwnedUnit owned = Prep.Roster.Get(unit);
            if (owned == null)
            {
                return RunResult.EmptySlot;
            }

            if (!owned.CanTakeSlot)
            {
                return RunResult.InvalidChoice;
            }

            owned.AddSlot();
            Prep.NotifyUnitsChanged();
            EndCampChoice(CampChoice.Forge);
            return RunResult.Ok;
        }

        /// <summary>At a camp with Long Rest: leaves after one choice, giving up the second.</summary>
        public RunResult LeaveCamp()
        {
            if (Phase != RunPhase.Camp)
            {
                return RunResult.WrongPhase;
            }

            if (campChoices.Count == 0)
            {
                return RunResult.InvalidChoice;
            }

            Leave();
            return RunResult.Ok;
        }

        /// <summary>The slots of the party's units a camp's Forge can give another gear slot, bench first, then the board.</summary>
        public List<Slot> ForgeChoices()
        {
            var choices = new List<Slot>();
            foreach ((Slot slot, OwnedUnit unit) in Prep.Roster.Occupied())
            {
                if (unit.CanTakeSlot)
                {
                    choices.Add(slot);
                }
            }

            return choices;
        }

        /// <summary>Whether a camp can carve faces into this class: one of the run's classes, with at least <see cref="RunRules.CARVE_FACES"/> faces of another class.</summary>
        public bool CanCarve(UnitClass unitClass)
        {
            return IsRunClass(unitClass) && Prep.Dice.CanTakeCarve(unitClass);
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
            fallenAfterWin = data.fallenAfterWin;
            position = data.positionFloor == 0 ? (StopId?)null : new StopId(data.positionFloor, data.positionIndex);
            path = RunSaveCodec.ReadPath(Map, data);
            offers = RunSaveCodec.ReadOffers(content, data);
            faceOffers = RunSaveCodec.ReadFaceOffers(data);
            facePlacement = RunSaveCodec.ReadFacePlacement(data, faceOffers, CurrentEvent);
            fallen = RunSaveCodec.ReadFallen(content, data, Prep.Roster, Prep.Bonuses);
            leaderOffers = RunPicksCodec.ReadLeaderOffers(data);
            captainOffers = RunPicksCodec.ReadCaptainOffers(content, data);
            boonOffers = RunPicksCodec.ReadBoonOffers(data, Prep.Bonuses, Prep.Dice);
            gildedPathLeft = RunPicksCodec.ReadGildedPathLeft(data, Prep.Bonuses, Prep.Dice);
            boonRerollUsed = data.boonRerollUsed;
            eliteWon = data.eliteWon;
            campChoices = RunPicksCodec.ReadCampChoices(data, Prep.Bonuses);
        }

        private void Arrive(StopId id)
        {
            position = id;
            path.Add(id);
            FloorReached = Math.Max(FloorReached, id.Floor);
            MapStop stop = Map.Stop(id);
            if (stop.GroupId == OpeningTutorial.RECRUIT_GROUP)
            {
                Prep.Dice.SetFirstRecruit(content.Units.Find(OpeningTutorial.RECRUIT_ID), Prep.Party.Level);
            }

            switch (stop.Type)
            {
                case StopType.Merchant:
                    Phase = RunPhase.Merchant;
                    offers = offerRoller.MerchantOffers(rewardRandom);
                    faceOffers = offerRoller.FaceOffers(Prep.Dice, rewardRandom, RunRules.MERCHANT_FACE_OFFERS, RunRules.MERCHANT_FACE_PRICE);
                    break;
                case StopType.Event:
                    Phase = RunPhase.Event;
                    break;
                case StopType.Camp:
                    Phase = RunPhase.Camp;
                    break;
                case StopType.Blacksmith:
                    Phase = RunPhase.Blacksmith;
                    break;
                default:
                    Phase = RunPhase.Prep;
                    break;
            }

            Changed();
            OnSavePoint?.Invoke();
        }

        /// <summary>
        /// Pays the hearts for the units that fell and returns true, or, when the hearts can't cover them all, takes every one
        /// of them off the board to wait on the Fallen step and returns false. A unit costs what its rank is worth after the
        /// fight's XP (<see cref="RunBonuses.HeartCost"/>). With Field Medic the first slot, the first unit to fall, costs
        /// nothing and always stays.
        /// </summary>
        private bool PayForFallen(IReadOnlyCollection<Slot> slots)
        {
            var paid = new List<Slot>(slots ?? Array.Empty<Slot>());
            if (Prep.Bonuses.FirstFallIsFree && paid.Count > 0)
            {
                paid.RemoveAt(0);
            }

            if (paid.Count == 0)
            {
                return true;
            }

            int cost = 0;
            foreach (Slot slot in paid)
            {
                cost += Prep.Bonuses.HeartCost(Prep.Roster.Get(slot).Rank);
            }

            if (cost <= Hearts)
            {
                Hearts -= cost;
                return true;
            }

            fallen = new List<FallenUnit>();
            foreach (Slot slot in paid)
            {
                OwnedUnit unit = Prep.Roster.Get(slot);
                fallen.Add(new FallenUnit(slot, unit, Prep.Bonuses.HeartCost(unit.Rank)));
                Prep.Roster.Remove(slot);
            }

            Prep.NotifyUnitsChanged();
            return false;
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

        /// <summary>Where the run goes once the fallen are settled: a beaten boss wins the run, a loss that left no unit loses it, any other loss preps for the same stop again, an elite win offers its reward (with Bounty Hunter's gold and cards) and any other win returns to the map (<see cref="ReturnToMap"/>).</summary>
        private void ContinueAfterFight(bool isWin)
        {
            MapStop stop = CurrentStop;
            if (isWin && stop.Type == StopType.Boss)
            {
                Finish(RunStatus.Won);
                return;
            }

            if (!isWin && Prep.Roster.IsEmpty)
            {
                Finish(RunStatus.Lost);
                return;
            }

            if (!isWin)
            {
                Phase = RunPhase.Prep;
            }
            else if (stop.Type == StopType.Elite)
            {
                eliteWon = true;
                if (Prep.Bonuses.EliteBonusGold > 0)
                {
                    Prep.AddGold(Prep.Bonuses.EliteBonusGold);
                }

                offers = offerRoller.EliteOffers(rewardRandom, Prep.Bonuses.EliteGearOfferCount);
                faceOffers = offerRoller.FaceOffers(Prep.Dice, rewardRandom, RunRules.ELITE_FACE_OFFERS, 0);
                Phase = RunPhase.EliteReward;
            }
            else
            {
                ReturnToMap();
            }

            Changed();
            OnSavePoint?.Invoke();
        }

        /// <summary>A released unit gives back its worth in hearts (<see cref="RunBonuses.HeartCost"/>), the same a fall would cost.</summary>
        private void RefundHearts(OwnedUnit released)
        {
            Hearts += Prep.Bonuses.HeartCost(released.Rank);
            Changed();
        }

        private void GiveRandomUnit(int rank)
        {
            CatalogEntry unit = offerRoller.RandomUnit(rewardRandom);
            if (unit != null)
            {
                int recruitRank = Math.Min(RunRules.RewardRecruitRank(rank, Prep.Party.Level) + Prep.Bonuses.RecruitRankBonus, SimulationRules.MAX_RANK);
                Prep.AcquireUnit(unit, recruitRank, 0);
            }
        }

        private void GiveRandomGear()
        {
            OwnedGear? piece = offerRoller.RandomNormalGear(rewardRandom);
            if (piece.HasValue)
            {
                Prep.AddGear(piece.Value);
            }
        }

        private void PlaceGildedPathFace(int face)
        {
            Prep.Dice.Place(FaceKind.Gilded, face, Prep.Party.Level);
            gildedPathLeft--;
            Prep.NotifyUnitsChanged();
            Changed();
            if (gildedPathLeft == 0)
            {
                OnSavePoint?.Invoke();
            }
        }

        private RunResult LeaveWhen(RunPhase phase)
        {
            if (Phase != phase)
            {
                return RunResult.WrongPhase;
            }

            if (facePlacement.HasValue)
            {
                return RunResult.FacePlacementOpen;
            }

            Leave();
            return RunResult.Ok;
        }

        private FaceKind PlacingFaceOf(int index)
        {
            return Phase == RunPhase.Event ? CurrentEvent.Choices[index].Face.Value : faceOffers[index].Kind;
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

        /// <summary>A camp choice is made: the camp stays while it gives more (Long Rest), else the player leaves it.</summary>
        private void EndCampChoice(CampChoice choice)
        {
            campChoices.Add(choice);
            if (campChoices.Count < Prep.Bonuses.CampChoices)
            {
                Changed();
                OnSavePoint?.Invoke();
                return;
            }

            Leave();
        }

        /// <summary>Leaves a stop that has no fight to go on with (the reward, merchant, blacksmith, event or camp) for the map; an open boon pick is saved at once.</summary>
        private void Leave()
        {
            ReturnToMap();
            Changed();
            if (Phase == RunPhase.BoonPick)
            {
                OnSavePoint?.Invoke();
            }
        }

        /// <summary>
        /// Every return to the map goes through here: the stop's offers and camp choices end, and the player picks a boon
        /// first when one is due (<see cref="BoonPicks.IsDue"/>), else chooses the next stop.
        /// </summary>
        private void ReturnToMap()
        {
            offers = Array.Empty<GearOffer>();
            faceOffers = Array.Empty<FaceOffer>();
            facePlacement = null;
            campChoices.Clear();
            if (BoonPicks.IsDue(Prep.Bonuses.Boons.Count, CurrentStop.Id.Floor, eliteWon))
            {
                boonOffers = BoonPicks.Offer(Prep.Bonuses, Prep.Dice, rewardRandom, Array.Empty<BoonKind>());
                boonRerollUsed = false;
            }

            Phase = boonOffers.Length > 0 ? RunPhase.BoonPick : RunPhase.ChooseStop;
        }

        private void Finish(RunStatus status)
        {
            Status = status;
            Phase = RunPhase.Over;
            offers = Array.Empty<GearOffer>();
            faceOffers = Array.Empty<FaceOffer>();
            facePlacement = null;
            fallen = new List<FallenUnit>();
            fallenAfterWin = false;
            leaderOffers = Array.Empty<LeaderKind>();
            captainOffers = Array.Empty<CatalogEntry>();
            boonOffers = Array.Empty<BoonKind>();
            boonRerollUsed = false;
            campChoices.Clear();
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
