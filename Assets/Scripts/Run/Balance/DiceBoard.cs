using System.Collections.Generic;
using Autobattler.Simulation;

namespace Autobattler.Run
{
    /// <summary>
    /// A board an imperfect player might field on a floor: a random class rotation and three uncarved
    /// dice, thrown on every prep so far at that prep's party level. Each throw claims a random useful face (a copy of a
    /// board unit below the top rank, a new unit while the board has room, or on a full board a new unit of a higher
    /// tier than the lowest board unit, which it replaces); a throw with none is rethrown once while the rethrow gold
    /// lasts, else passed. Every unit has the fight XP of the floors before.
    /// </summary>
    public static class DiceBoard
    {
        public static BoardUnit[] Build(UnitCatalog catalog, int floor, SeededRandom random)
        {
            UnitClass[] rotation = ClassRotation.Pick(random);
            var roller = new DiceRoller(catalog, rotation);
            var dice = new RecruitDie[RunRules.DICE_COUNT];
            for (int die = 0; die < dice.Length; die++)
            {
                dice[die] = new RecruitDie(System.Array.ConvertAll(rotation, DieFace.Of));
            }

            int fightXp = BalanceEconomy.FightXpBeforeFloor(floor);
            var claims = new DiceClaims(fightXp);
            int rethrows = 0;
            for (int prep = 1; prep <= floor; prep++)
            {
                int partyLevel = DiceEconomy.PartyLevelAtFloor(prep);
                int boardSize = RunRules.ActBoardSize(RunRules.CURRENT_ACT);
                for (int roll = 0; roll < DiceEconomy.RollsAtPrep(prep); roll++)
                {
                    List<CatalogEntry> useful = claims.UsefulFaces(Throw(roller, dice, partyLevel, random), boardSize);
                    if (useful.Count == 0 && rethrows < DiceEconomy.RethrowsBeforeFloor(prep))
                    {
                        rethrows++;
                        useful = claims.UsefulFaces(Throw(roller, dice, partyLevel, random), boardSize);
                    }

                    if (useful.Count > 0)
                    {
                        claims.Claim(useful[random.NextInt(useful.Count)], boardSize);
                    }
                }
            }

            return claims.Board();
        }

        private static CatalogEntry[] Throw(DiceRoller roller, RecruitDie[] dice, int partyLevel, SeededRandom random)
        {
            var cards = new CatalogEntry[dice.Length];
            for (int die = 0; die < dice.Length; die++)
            {
                cards[die] = roller.RollUnit(dice[die].FaceAt(roller.RollFace(random)).Class, partyLevel, random);
            }

            return cards;
        }
    }
}
