using System;
using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// The player's prep screen state: gold, party level, shop or Recruit dice (by the <see cref="RunMode"/>), bench and
    /// board (every unit with its own rank and XP). Every change goes through its methods, which return a
    /// <see cref="PrepResult"/> (nothing changes unless it is Ok). All randomness comes from one seeded generator, so the
    /// same seed and the same actions always give the same shops and throws.
    /// </summary>
    public sealed class PrepState
    {
        private readonly SeededRandom random;
        private readonly Shop shop;
        private readonly DiceTray dice;
        private readonly Roster roster = new Roster();
        private readonly PartyLevel party = new PartyLevel();

        /// <param name="seed">Seeds the class rotation and every shop roll or dice throw of the run.</param>
        /// <param name="mode">Shop runs buy units from the shop; Dice runs claim them from the Recruit dice, which get <see cref="RunRules.DICE_FIRST_PREP_ROLLS"/> rolls at the first prep.</param>
        public PrepState(UnitCatalog catalog, int seed, int startingGold = 0, RunMode mode = RunMode.Shop)
        {
            random = new SeededRandom(seed);
            Classes = ClassRotation.Pick(random);
            Mode = mode;
            if (mode == RunMode.Dice)
            {
                dice = new DiceTray(new DiceRoller(catalog, Classes), random, StartingFaces(Classes));
                dice.StartRolls(RunRules.DICE_FIRST_PREP_ROLLS, party.Level);
            }
            else
            {
                shop = new Shop(new ShopRoller(catalog, Classes), random);
                shop.Refresh(party.Level);
            }

            Gold = startingGold;
        }

        private PrepState(UnitCatalog catalog, PrepSaveData data)
        {
            PrepSaveReader.CheckCounters(data);
            random = SeededRandom.FromState(data.randomState);
            Classes = PrepSaveReader.ReadClasses(data);
            Mode = PrepSaveReader.ReadMode(data);
            if (Mode == RunMode.Dice)
            {
                dice = new DiceTray(new DiceRoller(catalog, Classes), random, PrepSaveReader.ReadDiceFaces(data, Classes));
                PrepSaveReader.ReadThrow(dice, catalog, data);
            }
            else
            {
                shop = new Shop(new ShopRoller(catalog, Classes), random);
                shop.Restore(PrepSaveReader.ReadShopCards(catalog, data), data.shopFrozen);
            }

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

        /// <summary>Raised after <see cref="OnChanged"/> when a unit picked its promotion branch (<see cref="PromoteUnit"/>), with its slot.</summary>
        public event Action<Slot> OnPromoted;

        /// <summary>Raised after <see cref="OnChanged"/> for every unit on the board that ranked up from a fight (<see cref="CompleteFight"/>), with its slot and new rank.</summary>
        public event Action<Slot, int> OnRankedUp;

        /// <summary>Raised after <see cref="OnChanged"/> with the new level whenever the party level goes up.</summary>
        public event Action<int> OnLeveledUp;

        /// <summary>Raised after <see cref="OnChanged"/> when the shop shows new cards: a reroll, or the free refresh after a fight (not while frozen).</summary>
        public event Action OnShopRefreshed;

        /// <summary>Raised after <see cref="OnChanged"/> when the Recruit dice show a new throw: a rethrow, the next roll after a claim or a pass, or a new prep's first throw.</summary>
        public event Action OnDiceThrown;

        /// <summary>Raised after <see cref="OnUnitBought"/> with the die (0 to 2) whose face was claimed.</summary>
        public event Action<int> OnFaceClaimed;

        /// <summary>Raised after <see cref="OnChanged"/> when a roll was passed without a claim.</summary>
        public event Action OnRollPassed;

        /// <summary>Goes up by one on every successful action, so a screen can redraw when it differs from what it drew.</summary>
        public int Version { get; private set; }

        public int Gold { get; private set; }

        /// <summary>The 6 classes whose units this run's shop sells.</summary>
        public IReadOnlyList<UnitClass> Classes { get; }

        /// <summary>How this run recruits: from the shop or from the Recruit dice.</summary>
        public RunMode Mode { get; }

        public PartyLevel Party => party;

        /// <summary>The shop of a Shop run; null in a Dice run.</summary>
        public Shop Shop => shop;

        /// <summary>The Recruit dice of a Dice run; null in a Shop run.</summary>
        public DiceTray Dice => dice;

        public Roster Roster => roster;

        /// <summary>Buys a shop card (0 to 2) into the first free bench slot, as a new unit of its own even when a copy is owned; the card slot stays empty until the next refresh.</summary>
        public PrepResult BuyCard(int cardIndex)
        {
            if (Mode != RunMode.Shop)
            {
                return PrepResult.WrongMode;
            }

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
            int? sellPriceLimit = recruitRank > RunRules.RECRUIT_RANK ? card.Price : (int?)null;
            TakeIn(new OwnedUnit(card, recruitRank, sellPriceLimit: sellPriceLimit));
            return PrepResult.Ok;
        }

        /// <summary>
        /// Claims the unit a die (0 to 2) shows in the current throw, for free, into the first free bench slot. It joins at
        /// the recruit rank and sells for nothing. It uses up a roll, and the dice are thrown again at once while rolls are left.
        /// </summary>
        public PrepResult ClaimFace(int die)
        {
            if (Mode != RunMode.Dice)
            {
                return PrepResult.WrongMode;
            }

            if (die < 0 || die >= RunRules.DICE_COUNT)
            {
                return PrepResult.InvalidCard;
            }

            if (dice.RollsLeft == 0)
            {
                return PrepResult.NoRollsLeft;
            }

            CatalogEntry card = dice.CardAt(die);
            if (card == null)
            {
                return PrepResult.EmptyCard;
            }

            if (!roster.HasFreeBenchSlot)
            {
                return PrepResult.BenchFull;
            }

            dice.UseRoll(party.Level);
            TakeIn(new OwnedUnit(card, RunRules.RecruitRankAtPartyLevel(party.Level), sellPriceLimit: 0));
            OnFaceClaimed?.Invoke(die);
            RaiseIfThrown();
            return PrepResult.Ok;
        }

        /// <summary>Pays <see cref="RunRules.RETHROW_COST"/> gold for a new throw of the same roll; the rolls left stay the same.</summary>
        public PrepResult Rethrow()
        {
            if (Mode != RunMode.Dice)
            {
                return PrepResult.WrongMode;
            }

            if (dice.RollsLeft == 0)
            {
                return PrepResult.NoRollsLeft;
            }

            if (Gold < RunRules.RETHROW_COST)
            {
                return PrepResult.NotEnoughGold;
            }

            Gold -= RunRules.RETHROW_COST;
            dice.Throw(party.Level);
            NotifyChanged();
            OnDiceThrown?.Invoke();
            return PrepResult.Ok;
        }

        /// <summary>Uses up a roll without claiming anything; the dice are thrown again at once while rolls are left.</summary>
        public PrepResult PassRoll()
        {
            if (Mode != RunMode.Dice)
            {
                return PrepResult.WrongMode;
            }

            if (dice.RollsLeft == 0)
            {
                return PrepResult.NoRollsLeft;
            }

            dice.UseRoll(party.Level);
            NotifyChanged();
            OnRollPassed?.Invoke();
            RaiseIfThrown();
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
            int? sellPriceLimit = rank > RunRules.RECRUIT_RANK ? (price > 0 ? price : entry.Price) : (int?)null;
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

        /// <summary>
        /// Gives the unit in a slot the promotion branch the player picked, which reshapes its own move. A unit may pick
        /// once it reaches <see cref="RunRules.PROMOTION_RANK"/>, any time during prep, and only once.
        /// </summary>
        public PrepResult PromoteUnit(Slot slot, PromotionBranch branch)
        {
            PrepResult result = CheckPromote(slot, branch);
            if (result == PrepResult.Ok)
            {
                roster.Get(slot).Promote(branch);
                NotifyChanged();
                OnPromoted?.Invoke(slot);
            }

            return result;
        }

        /// <summary>Whether <see cref="PromoteUnit"/> would work, and the reason when it would not. Changes nothing.</summary>
        public PrepResult CheckPromote(Slot slot, PromotionBranch branch)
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

            if (branch != PromotionBranch.First && branch != PromotionBranch.Second)
            {
                return PrepResult.NoSuchBranch;
            }

            if (unit.Branch != PromotionBranch.None)
            {
                return PrepResult.AlreadyPromoted;
            }

            return unit.CanPromote ? PrepResult.Ok : PrepResult.NotPromotable;
        }

        /// <summary>Pays for 3 new cards; it clears the freeze.</summary>
        public PrepResult Reroll()
        {
            if (Mode != RunMode.Shop)
            {
                return PrepResult.WrongMode;
            }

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

        /// <summary>Freezes or unfreezes the shop. It only fails in a Dice run, which has no shop.</summary>
        public PrepResult ToggleFreeze()
        {
            if (Mode != RunMode.Shop)
            {
                return PrepResult.WrongMode;
            }

            shop.ToggleFreeze();
            NotifyChanged();
            return PrepResult.Ok;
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
        /// (unless frozen), or in a Dice run the next prep's <see cref="RunRules.DICE_ROLLS_PER_PREP"/> rolls and their
        /// first throw. Gold income is separate (<see cref="AddGold"/>), since the practice loop and the real run pay
        /// different amounts.
        /// </summary>
        /// <param name="grantRolls">False gives a Dice run no rolls for the next prep (a boss retry).</param>
        public void CompleteFight(FightOutcome outcome, bool grantRolls = true)
        {
            int levelBefore = party.Level;
            bool wasFrozen = shop != null && shop.IsFrozen;
            party.AddXp(RunRules.FIGHT_XP);
            List<(Slot Slot, int Rank)> rankedUp = GiveBoardXp(outcome);
            if (Mode == RunMode.Dice)
            {
                dice.StartRolls(grantRolls ? RunRules.DICE_ROLLS_PER_PREP : 0, party.Level);
            }
            else
            {
                shop.Refresh(party.Level);
            }

            NotifyChanged();
            RaiseIfLeveledUp(levelBefore);
            foreach ((Slot slot, int rank) in rankedUp)
            {
                OnRankedUp?.Invoke(slot, rank);
            }

            if (Mode == RunMode.Dice)
            {
                RaiseIfThrown();
            }
            else if (!wasFrozen)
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

        /// <summary>The board as team A for a fight, each unit keeping its rank, cell and promoted move.</summary>
        /// <param name="definitionOf">Turns a catalog id and the unit's move form into the unit's stats and move (the game layer supplies it).</param>
        public TeamSetup BuildTeam(Func<string, MoveForm, UnitDefinition> definitionOf)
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

        /// <summary>A new tray has one face of each of the run's classes on every die.</summary>
        private static UnitClass[] StartingFaces(IReadOnlyList<UnitClass> classes)
        {
            var faces = new UnitClass[DiceTray.FACE_COUNT];
            for (int face = 0; face < faces.Length; face++)
            {
                faces[face] = classes[face % RunRules.DIE_FACES];
            }

            return faces;
        }

        private void RaiseIfThrown()
        {
            if (dice.RollsLeft > 0)
            {
                OnDiceThrown?.Invoke();
            }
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
