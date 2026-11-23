using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// One Act run: the map and where the player stands on it, lives, the prep state, and what each stop asks of the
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
        private StopId? position;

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
        /// start of its prep with the shop already rolled, and after each fight that did not end the run. Not raised
        /// when the run ends: delete the save then.
        /// </summary>
        public event Action OnSavePoint;

        public int Version { get; private set; }
        public int Seed { get; }
        public ActMap Map { get; }

        /// <summary>The prep state: gold, shop, bench, board, party level. The screens use it directly for prep actions.</summary>
        public PrepState Prep { get; }

        public RunStatus Status { get; private set; }
        public RunPhase Phase { get; private set; }
        public int Lives { get; private set; } = RunRules.STARTING_LIVES;

        /// <summary>The stop the player is on, or null before the first move.</summary>
        public StopId? Position => position;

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

        /// <summary>During prep: the enemy group of the fight. Null in any other phase.</summary>
        public EnemyGroup CurrentGroup => Phase == RunPhase.Prep ? content.Groups.Find(CurrentStop.GroupId) : null;

        /// <summary>The seed to simulate the next fight with; it differs for every fight of the run, boss retries and draws included.</summary>
        public int FightSeed => RunSeeds.Fight(Seed, FightsWon + FightsLost + FightsDrawn);

        /// <summary>At an elite reward or the merchant: the units on offer. A slot the player has taken is null.</summary>
        public IReadOnlyList<UnitOffer> Offers => offers;

        /// <summary>At an event stop: the event. Null in any other phase.</summary>
        public EventDefinition CurrentEvent => Phase == RunPhase.Event ? content.Events.Find(CurrentStop.EventId) : null;

        /// <summary>Starts a run: a new map from the seed, 4 lives, 10 gold and the player standing before floor 1.</summary>
        public static RunState Start(RunContent content, int seed)
        {
            ActMap map = ActMapGenerator.Generate(seed, content);
            var prep = new PrepState(content.Units, seed, RunRules.STARTING_GOLD);
            return new RunState(content, seed, map, prep, new SeededRandom(RunSeeds.Rewards(seed)));
        }

        /// <summary>
        /// Rebuilds a run from <see cref="Save"/>. It needs the same content (units, groups, events) the run was made
        /// with, and refuses a save that does not fit it with a <see cref="RunSaveException"/>.
        /// </summary>
        public static RunState Load(RunContent content, RunSaveData data)
        {
            RunSaveException.Require(data != null, "There is no save to load.");
            RunSaveException.Require(data.version == RunRules.SAVE_VERSION, "The save has version " + data.version + ", not " + RunRules.SAVE_VERSION + ".");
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
                phase = Phase,
                status = Status,
                lives = Lives,
                floorReached = FloorReached,
                fightsWon = FightsWon,
                fightsLost = FightsLost,
                fightsDrawn = FightsDrawn,
                offers = RunSaveCodec.WriteOffers(offers),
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
        /// Ends the fight of the current stop with the player's result. It pays <see cref="RunRules.FightGold"/>, takes a
        /// life for a loss (and for a draw at the boss, so the boss can't be farmed), and completes the fight in the prep
        /// state (+2 XP and a shop refresh). Then: the boss won ends
        /// the run Won; 0 lives ends it Lost; after an elite win the player picks a reward; after a boss loss or draw
        /// the player preps for the boss again; after any other fight the player is back on the map.
        /// </summary>
        public RunResult ResolveFight(FightOutcome outcome)
        {
            if (Phase != RunPhase.Prep)
            {
                return RunResult.WrongPhase;
            }

            MapStop stop = CurrentStop;
            Prep.AddGold(RunRules.FightGold(stop.Id.Floor, outcome));
            bool isBoss = stop.Type == StopType.Boss;
            RecordOutcome(outcome, isBoss);
            Prep.CompleteFight();

            if (isBoss && outcome == FightOutcome.Win)
            {
                Finish(RunStatus.Won);
            }
            else if (Lives <= 0)
            {
                Finish(RunStatus.Lost);
            }
            else
            {
                if (stop.Type == StopType.Elite && outcome == FightOutcome.Win)
                {
                    offers = offerRoller.EliteOffers(rewardRandom);
                    Phase = RunPhase.EliteReward;
                }
                else if (!isBoss)
                {
                    Phase = RunPhase.ChooseStop;
                }

                Changed();
                OnSavePoint?.Invoke();
            }

            return RunResult.Ok;
        }

        /// <summary>
        /// The star level taking an offered unit would produce (2 when it completes a merge, 3 when that completes
        /// another), or 0 when it merges with nothing. Screens ask "Taking this merges into a 2 star" before
        /// <see cref="TakeOffer"/>, which is the confirmation. Changes nothing.
        /// </summary>
        public int MergeStarIfTaken(int offerIndex)
        {
            bool exists = offerIndex >= 0 && offerIndex < offers.Length && offers[offerIndex] != null;
            return exists ? Prep.MergeStarIfAdded(offers[offerIndex].Entry, offers[offerIndex].StarLevel) : 0;
        }

        /// <summary>
        /// Takes an offered unit. At an elite reward it is free and ends the reward; at the merchant it costs the offer's
        /// price and the player may keep buying. A unit needs a bench slot unless it completes a merge.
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

            PrepResult result = Prep.AcquireUnit(offer.Entry, offer.StarLevel, offer.Price);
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

        /// <summary>Whether an event choice can be taken: Ok, or why not (it would take the last life, cost gold the player lacks, or give a unit with a full bench).</summary>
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
            if (Lives + choice.LivesChange <= 0)
            {
                return RunResult.WouldEndRun;
            }

            if (Prep.Gold + choice.GoldChange < 0)
            {
                return RunResult.NotEnoughGold;
            }

            return choice.UnitStar > 0 && !Prep.Roster.HasFreeBenchSlot ? RunResult.BenchFull : RunResult.Ok;
        }

        /// <summary>Takes an event choice: its gold and lives changes, XP and random unit, then back to the map.</summary>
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

            Lives = Math.Min(Lives + choice.LivesChange, RunRules.MAX_LIVES);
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

        /// <summary>At a camp: regain a life (up to the maximum; nothing happens at full lives).</summary>
        public RunResult CampRest()
        {
            if (Phase != RunPhase.Camp)
            {
                return RunResult.WrongPhase;
            }

            Lives = Math.Min(Lives + RunRules.CAMP_LIVES, RunRules.MAX_LIVES);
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

        /// <summary>The player gives the run up: it ends as a defeat, the same way a loss at 0 lives does. Does nothing once the run is over.</summary>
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
            Lives = data.lives;
            FloorReached = data.floorReached;
            FightsWon = data.fightsWon;
            FightsLost = data.fightsLost;
            FightsDrawn = data.fightsDrawn;
            position = data.positionFloor == 0 ? (StopId?)null : new StopId(data.positionFloor, data.positionIndex);
            offers = RunSaveCodec.ReadOffers(content, data);
        }

        private void Arrive(StopId id)
        {
            position = id;
            FloorReached = Math.Max(FloorReached, id.Floor);
            switch (Map.Stop(id).Type)
            {
                case StopType.Merchant:
                    Phase = RunPhase.Merchant;
                    offers = offerRoller.MerchantOffers(rewardRandom);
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

        private void RecordOutcome(FightOutcome outcome, bool isBoss)
        {
            switch (outcome)
            {
                case FightOutcome.Win:
                    FightsWon++;
                    break;
                case FightOutcome.Loss:
                    FightsLost++;
                    Lives--;
                    break;
                default:
                    FightsDrawn++;
                    if (isBoss)
                    {
                        Lives--;
                    }

                    break;
            }
        }

        private void GiveRandomUnit(int starLevel)
        {
            CatalogEntry unit = offerRoller.RandomUnit(rewardRandom);
            if (unit != null)
            {
                Prep.AcquireUnit(unit, starLevel, 0);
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
