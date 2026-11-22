using Autobattler.Run;

namespace Autobattler
{
    /// <summary>The shown names of the classes. The text is in Text.csv under <c>class.paladin</c>, <c>class.rogue</c> and so on.</summary>
    public static class ClassText
    {
        public static string KeyOf(UnitClass unitClass)
        {
            return "class." + unitClass.ToString().ToLowerInvariant();
        }

        public static string NameOf(UnitClass unitClass)
        {
            return GameText.Get(KeyOf(unitClass));
        }
    }
}
