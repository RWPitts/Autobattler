using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The player's prep screen state: gold, party level, shop, bench and board. Every change goes through its
    /// methods, which return a <see cref="PrepResult"/> (nothing changes unless it is Ok). All randomness comes from
    /// one seeded generator, so the same seed and the same actions always give the same shops.
    /// </summary>
    public sealed class PrepState
    {
        private readonly SeededRandom random;
        private readonly Shop shop;
        private readonly Roster roster = new Roster();
        private readonly PartyLevel party = new PartyLevel();
        private int nextAcquiredOrder;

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
            nextAcquiredOrder = data.nextAcquiredOrder;
            Gold = data.gold;
        }

        /// <summary>Raised after every change; <see cref="Version"/> goes up with it.</summary>
        public event Action OnChanged;

        /// <summary>
        /// Raised after <see cref="OnChanged"/> when a bought or received unit (<see cref="AcquireUnit"/>) took a bench
        /// slot. Not raised when it merged at once (the unit never reached a slot): <see cref="OnMerged"/> reports that.
        /// </summary>
        public event Action<Slot> OnUnitBought;

        /// <summary>Raised after <see cref="OnChanged"/> once for every merge, lowest star level first, so a screen can show what happened.</summary>
        public event Action<MergeInfo> OnMerged;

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

        /// <summary>Buys a shop card (0 to 2) into the first free bench slot; the card slot stays empty until the next refresh.</summary>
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

            if (!roster.CanAdd(card))
            {
                return PrepResult.BenchFull;
            }

            Gold -= card.Price;
            shop.TakeCard(cardIndex);
            TakeIn(new OwnedUnit(card, 1, card.Price, nextAcquiredOrder++));
            return PrepResult.Ok;
        }

        /// <summary>
        /// Takes in a unit that did not come from the shop (an elite reward, the merchant, an event). It costs
        /// <paramref name="price"/> gold (0 when free), which is also what selling it refunds. It needs a free bench
        /// slot unless it completes a merge. Raises the same events as a bought card.
        /// </summary>
        public PrepResult AcquireUnit(CatalogEntry entry, int starLevel, int price)
        {
            if (price < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(price));
            }

            if (Gold < price)
            {
                return PrepResult.NotEnoughGold;
            }

            if (!roster.CanAdd(entry, starLevel))
            {
                return PrepResult.BenchFull;
            }

            Gold -= price;
            TakeIn(new OwnedUnit(entry, starLevel, price, nextAcquiredOrder++));
            return PrepResult.Ok;
        }

        /// <summary>The star level taking in a new copy of this unit (1 star unless said) would produce, like <see cref="MergeStarIfBought"/>: 0 when it merges with nothing.</summary>
        public int MergeStarIfAdded(CatalogEntry entry, int starLevel)
        {
            return roster.MergeStarIfAdded(entry, starLevel);
        }

        /// <summary>
        /// The star level buying a shop card would produce: 2 when it completes a merge, 3 when that merge completes
        /// another, and 0 when it would not merge (or the card is empty or does not exist). It looks only at the units
        /// owned, not at gold or bench room, and changes nothing.
        /// </summary>
        public int MergeStarIfBought(int cardIndex)
        {
            if (cardIndex < 0 || cardIndex >= RunRules.SHOP_SIZE)
            {
                return 0;
            }

            CatalogEntry card = shop.CardAt(cardIndex);
            return card == null ? 0 : roster.MergeStarIfAdded(card);
        }

        /// <summary>Sells the unit in a slot for all the gold spent on it, merged copies included.</summary>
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
            Gold += unit.GoldSpent;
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
        /// Call after each fight: +2 XP, then a free shop refresh (unless frozen). Gold income is separate
        /// (<see cref="AddGold"/>), since the practice loop and the real run pay different amounts.
        /// </summary>
        public void CompleteFight()
        {
            int levelBefore = party.Level;
            bool wasFrozen = shop.IsFrozen;
            party.AddXp(RunRules.FIGHT_XP);
            shop.Refresh(party.Level);
            NotifyChanged();
            RaiseIfLeveledUp(levelBefore);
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

        /// <summary>The board as team A for a fight, each unit keeping its star level and cell.</summary>
        /// <param name="definitionOf">Turns a catalog id into the unit's stats (the game layer supplies it).</param>
        public TeamSetup BuildTeam(Func<string, UnitDefinition> definitionOf)
        {
            return TeamBuilder.Build(roster, definitionOf);
        }

        /// <summary>Everything that has to be saved so that <see cref="Restore"/> gives back the same state, shop and random numbers included.</summary>
        public PrepSaveData Save()
        {
            return PrepSaveWriter.Write(this, random.State, nextAcquiredOrder);
        }

        /// <summary>Rebuilds a prep state from <see cref="Save"/>, refusing data that does not fit the catalog or the rules (<see cref="RunSaveException"/>).</summary>
        public static PrepState Restore(UnitCatalog catalog, PrepSaveData data)
        {
            RunSaveException.Require(data != null, "The save has no prep state.");
            return new PrepState(catalog, data);
        }

        private void TakeIn(OwnedUnit unit)
        {
            AddOutcome outcome = roster.Add(unit);
            NotifyChanged();
            if (outcome.Landed.HasValue)
            {
                OnUnitBought?.Invoke(outcome.Landed.Value);
            }

            foreach (MergeInfo merge in outcome.Merges)
            {
                OnMerged?.Invoke(merge);
            }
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
