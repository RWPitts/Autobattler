namespace Autobattler
{
    /// <summary>The words for a claim's bonus levels: the tag on a flying unit and the line over a training that used them.</summary>
    public static class BonusText
    {
        /// <summary>"+1 level" or "+N levels" for the bonus levels a claim carries (1 or more).</summary>
        public static string Tag(int bonusLevels)
        {
            return bonusLevels == 1 ? GameText.Get("dice.bonus_level") : GameText.Format("dice.bonus_levels", bonusLevels);
        }

        /// <summary>"+N% training": the extra training XP a copy's bonus levels give.</summary>
        public static string Training(int percent)
        {
            return GameText.Format("train.bonus", percent);
        }
    }
}
