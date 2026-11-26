using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The player's prep screen state: gold, party level, shop, bench and board (every unit with its own rank and XP). Every change goes through its
    /// methods, which return a <see cref="PrepResult"/> (nothing changes unless it is Ok). All randomness comes from
    /// one seeded generator, so the same seed and the same actions always give the same shops.
    /// </summary>
    public sealed class PrepState
    {
        private readonly SeededRandom random;
        private readonly Shop shop;
        private readonly Roster roster = new Roster();
        private readonly PartyLevel party = new PartyLevel();

        /// <param name="seed">Seeds the class rotation and every shop roll of the run.</param>
        public PrepState(UnitCatalog catalog, int seed, int startingGold = 0)
        {
            random = new SeededRandom(seed);
            Classes = ClassRotation.Pick(random);
            shop = new Shop(new ShopRoller(catalog, Classes), random);
            shop.Refresh(party.Level);
            Gold = startingGold;
        }

        private PrepState(UnitCatalog catalog, PrepSaveData data)
        {
            PrepSaveReader.CheckCounters(data);
            random = SeededRandom.FromState(data.randomState);
            Classes = PrepSaveReader.ReadClasses(data);
            shop = new Shop(new ShopRoller(catalog, Classes), random);
            shop.Restore(PrepSaveReader.ReadShopCards(catalog, data), data.shopFrozen);
            PrepSaveReader.ReadParty(party, data);
            PrepSaveReader.ReadUnits(roster, catalog, data);
            Gold = data.gold;
        }

        /// <summary>Raised after every change; <see cref="Version"/> goes up with it.</summary>
        public event Action OnChanged;

        /// <summary>Raised after <see cref="OnChanged"/> when a bought or received unit (<see cref="AcquireUnit"/>) took a bench slot.</summary>
        public event Action<Slot> OnUnitBought;

        /// <summary>Raised after <see cref="OnChanged"/> when a unit was trained with a copy (<see cref="TrainUnit"/>), so a screen can show what happened.</summary>
        public event Action<TrainInfo> OnTrained;

        /// <summary>Raised after <see cref="OnChanged"/> for every unit on the board that ranked up from a fight (<see cref="CompleteFight"/>), with its slot and new rank.</summary>
        public event Action<Slot, int> OnRankedUp;

        /// <summary>Raised after <see cref="OnChanged"/> with the new level whenever the party level goes up.</summary>
        public event Action<int> OnLeveledUp;

        /// <summary>Raised after <see cref="OnChanged"/> when the shop shows new cards: a reroll, or the free refresh after a fight (not while frozen).</summary>
        public event Action OnShopRefreshed;

        /// <summary>Goes up by one on every successful action, so a screen can redraw when it differs from what it drew.</summary>
        public int Version { get; private set; }

        public int Gold { get; private set; }

        /// <summary>The 6 classes whose units this run's shop sells.</summary>
        public IReadOnlyList<UnitClass> Classes { get; }

        public PartyLevel Party => party;
        public Shop Shop => shop;
        public Roster Roster => roster;

        /// <summary>Buys a shop card (0 to 2) into the first free bench slot, as a new unit of its own even when a copy is owned; the card slot stays empty until the next refresh.</summary>
        public PrepResult BuyCard(int cardIndex)
        {
            if (cardIndex < 0 || cardIndex >= RunRules.SHOP_SIZE)
            {
                return PrepResult.InvalidCard;
            }

            CatalogEntry card = shop.CardAt(cardIndex);
            if (card == null)
            {
                return PrepResult.EmptyCard;
            }

            if (Gold < card.Price)
            {
                return PrepResult.NotEnoughGold;
            }

            if (!roster.HasFreeBenchSlot)
            {
                return PrepResult.BenchFull;
            }

            Gold -= card.Price;
            shop.TakeCard(cardIndex);
            int recruitRank = RunRules.RecruitRankAtPartyLevel(party.Level);
            int sellPriceLimit = recruitRank > RunRules.RECRUIT_RANK ? card.Price : 0;
            TakeIn(new OwnedUnit(card, recruitRank, sellPriceLimit: sellPriceLimit));
            return PrepResult.Ok;
        }

        /// <summary>
        /// Takes in a unit that did not come from the shop (an elite reward, the merchant, an event). It costs
        /// <paramref name="price"/> gold (0 when free) and joins at the given rank. It needs a free bench slot. Raises
        /// the same events as a bought card. Above the opening recruit rank it never sells for more than it cost, or than
        /// its base price when it was free.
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
            int sellPriceLimit = rank > RunRules.RECRUIT_RANK ? (price > 0 ? price : entry.Price) : 0;
            TakeIn(new OwnedUnit(entry, rank, sellPriceLimit: sellPriceLimit));
            return PrepResult.Ok;
        }

        /// <summary>Sells the unit in a slot for its price scaled by its rank: price x (rank + 3) / 4, rounded down.</summary>
        public PrepResult SellUnit(Slot slot)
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
            Gold += unit.SellPrice;
            NotifyChanged();
            return PrepResult.Ok;
        }

        /// <summary>Moves a unit; a unit already in the target slot swaps places with it. The board holds at most the party level's board size.</summary>
        public PrepResult MoveUnit(Slot from, Slot to)
        {
            PrepResult result = roster.Move(from, to, party.BoardSize);
            if (result == PrepResult.Ok)
            {
                NotifyChanged();
            }

            return result;
        }

        /// <summary>Whether <see cref="MoveUnit"/> would work, and the reason when it would not (Ok, or what the refusal would be). Changes nothing.</summary>
        public PrepResult CheckMove(Slot from, Slot to)
        {
            return roster.CheckMove(from, to, party.BoardSize);
        }

        /// <summary>
        /// Trains the unit in <paramref name="target"/> with the copy in <paramref name="copy"/>, a unit of the same
        /// kind in another slot: the target gains 4 XP plus all the XP the copy stood for, and the copy is used up.
        /// </summary>
        public PrepResult TrainUnit(Slot copy, Slot target)
        {
            PrepResult result = roster.Train(copy, target, out TrainInfo info);
            if (result == PrepResult.Ok)
            {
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

        /// <summary>Pays for 3 new cards; it clears the freeze.</summary>
        public PrepResult Reroll()
        {
            if (Gold < RunRules.REROLL_COST)
            {
                return PrepResult.NotEnoughGold;
            }

            Gold -= RunRules.REROLL_COST;
            shop.Reroll(party.Level);
            NotifyChanged();
            OnShopRefreshed?.Invoke();
            return PrepResult.Ok;
        }

        /// <summary>Freezes or unfreezes the shop. It cannot fail, so it returns nothing.</summary>
        public void ToggleFreeze()
        {
            shop.ToggleFreeze();
            NotifyChanged();
        }

        /// <summary>Pays 4 gold for 4 XP. Refused (and free) at the maximum party level.</summary>
        public PrepResult BuyXp()
        {
            if (party.IsMax)
            {
                return PrepResult.MaxLevel;
            }

            if (Gold < RunRules.XP_PURCHASE_COST)
            {
                return PrepResult.NotEnoughGold;
            }

            Gold -= RunRules.XP_PURCHASE_COST;
            GainXp(RunRules.XP_PURCHASE_AMOUNT);
            return PrepResult.Ok;
        }

        /// <summary>Gives free XP (a camp, an event); it may level the party up. Nothing is kept at the maximum level.</summary>
        public void AddXp(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            GainXp(amount);
        }

        /// <summary>
        /// Call after each fight: 2 party XP, 2 XP for every unit on the board (3 for a win), then a free shop refresh
        /// (unless frozen). Gold income is separate (<see cref="AddGold"/>), since the practice loop and the real run
        /// pay different amounts.
        /// </summary>
        public void CompleteFight(FightOutcome outcome)
        {
            int levelBefore = party.Level;
            bool wasFrozen = shop.IsFrozen;
            party.AddXp(RunRules.FIGHT_XP);
            List<(Slot Slot, int Rank)> rankedUp = GiveBoardXp(outcome);
            shop.Refresh(party.Level);
            NotifyChanged();
            RaiseIfLeveledUp(levelBefore);
            foreach ((Slot slot, int rank) in rankedUp)
            {
                OnRankedUp?.Invoke(slot, rank);
            }

            if (!wasFrozen)
            {
                OnShopRefreshed?.Invoke();
            }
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

        /// <summary>Pays gold that is not a purchase (an event's cost). Refused, and nothing changes, when there is not enough.</summary>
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

        /// <summary>The board as team A for a fight, each unit keeping its rank and cell.</summary>
        /// <param name="definitionOf">Turns a catalog id into the unit's stats (the game layer supplies it).</param>
        public TeamSetup BuildTeam(Func<string, UnitDefinition> definitionOf)
        {
            return TeamBuilder.Build(roster, definitionOf);
        }

        /// <summary>Everything that has to be saved so that <see cref="Restore"/> gives back the same state, shop and random numbers included.</summary>
        public PrepSaveData Save()
        {
            return PrepSaveWriter.Write(this, random.State);
        }

        /// <summary>Rebuilds a prep state from <see cref="Save"/>, refusing data that does not fit the catalog or the rules (<see cref="RunSaveException"/>).</summary>
        public static PrepState Restore(UnitCatalog catalog, PrepSaveData data)
        {
            RunSaveException.Require(data != null, "The save has no prep state.");
            return new PrepState(catalog, data);
        }

        /// <summary>Raises <see cref="OnChanged"/> after the run changed a unit directly (a heal, a wound or a unit coming back), so the screens redraw.</summary>
        internal void NotifyUnitsChanged()
        {
            NotifyChanged();
        }

        private void TakeIn(OwnedUnit unit)
        {
            Slot landed = roster.Add(unit);
            NotifyChanged();
            OnUnitBought?.Invoke(landed);
        }

        private List<(Slot Slot, int Rank)> GiveBoardXp(FightOutcome outcome)
        {
            int amount = RunRules.FIGHT_UNIT_XP + (outcome == FightOutcome.Win ? RunRules.WIN_UNIT_XP : 0);
            var rankedUp = new List<(Slot, int)>();
            foreach ((Slot slot, OwnedUnit unit) in roster.Occupied())
            {
                if (!slot.IsBench && unit.AddXp(amount) > 0)
                {
                    rankedUp.Add((slot, unit.Rank));
                }
            }

            return rankedUp;
        }

        private void GainXp(int amount)
        {
            int levelBefore = party.Level;
            party.AddXp(amount);
            NotifyChanged();
            RaiseIfLeveledUp(levelBefore);
        }

        private void NotifyChanged()
        {
            Version++;
            OnChanged?.Invoke();
        }

        private void RaiseIfLeveledUp(int levelBefore)
        {
            if (party.Level > levelBefore)
            {
                OnLeveledUp?.Invoke(party.Level);
            }
        }
    }
}
