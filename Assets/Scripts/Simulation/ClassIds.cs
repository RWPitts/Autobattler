namespace Autobattler.Simulation
{
    /// <summary>
    /// The class ids the class traits look for (see <see cref="UnitDefinition.ClassId"/>). The simulation knows no class names;
    /// these match the game's UnitClass values, which a test pins.
    /// </summary>
    public static class ClassIds
    {
        public const int PALADIN = 0;
        public const int ROGUE = 1;
        public const int DRUID = 2;
        public const int WIZARD = 3;
        public const int CLERIC = 4;
        public const int RANGER = 5;
        public const int WARLOCK = 6;
        public const int BARBARIAN = 7;
    }
}
