using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// A board an imperfect player might field on a floor: a random class rotation and its random starting dice
    /// (<see cref="StartingDice"/>), thrown on every prep so far with the Act's dice odds. Each throw claims a random
    /// useful face (a copy of a board unit below the top rank, a new unit while the board has room, or on a full board a
    /// new unit of a higher tier than the lowest board unit, which it replaces); a basic face (Gold, Gear, Training) is
    /// never useful here. A throw with none is rethrown once while the recruiting gold pays the prep's climbing Rethrow
    /// price, else passed. Every unit has the fight XP of the floors before.
    /// </summary>
    public static class DiceBoard
    {
        public static BoardUnit[] Build(UnitCatalog catalog, int floor, SeededRandom random)
        {
            UnitClass[] rotation = ClassRotation.Pick(random);
            var roller = new DiceRoller(catalog, rotation);
            DieFace[] faces = StartingDice.Roll(rotation, random);
            var dice = new RecruitDie[RunRules.DICE_COUNT];
            for (int die = 0; die < dice.Length; die++)
            {
                dice[die] = new RecruitDie(new System.ArraySegment<DieFace>(faces, die * RunRules.DIE_FACES, RunRules.DIE_FACES));
            }

            int fightXp = BalanceEconomy.FightXpBeforeFloor(floor);
            var claims = new DiceClaims(fightXp);
            int goldSpent = 0;
            for (int prep = 1; prep <= floor; prep++)
            {
                int boardSize = RunRules.ActBoardSize(RunRules.CURRENT_ACT);
                int paidThisPrep = 0;
                for (int roll = 0; roll < DiceEconomy.RollsAtPrep(prep); roll++)
                {
                    List<CatalogEntry> useful = claims.UsefulFaces(Throw(roller, dice, random), boardSize);
                    int cost = RunRules.RethrowCost(paidThisPrep);
                    if (useful.Count == 0 && goldSpent + cost <= DiceEconomy.GoldBeforeFloor(prep))
                    {
                        goldSpent += cost;
                        paidThisPrep++;
                        useful = claims.UsefulFaces(Throw(roller, dice, random), boardSize);
                    }

                    if (useful.Count > 0)
                    {
                        claims.Claim(useful[random.NextInt(useful.Count)], boardSize);
                    }
                }
            }

            return claims.Board();
        }

        private static CatalogEntry[] Throw(DiceRoller roller, RecruitDie[] dice, SeededRandom random)
        {
            var cards = new CatalogEntry[dice.Length];
            for (int die = 0; die < dice.Length; die++)
            {
                DieFace face = dice[die].FaceAt(roller.RollFace(random));
                cards[die] = face.HasClass ? roller.RollUnit(face.Class, RunRules.CURRENT_ACT, random) : null;
            }

            return cards;
        }
    }
}
