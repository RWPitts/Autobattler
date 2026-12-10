namespace Autobattler.Run
{
    /// <summary>Content shared by the campaign opening and its prep lessons.</summary>
    public static class OpeningTutorial
    {
        public const string STARTER_ID = "unit.shieldbearer.name";
        public const string RECRUIT_ID = "unit.pyromancer.name";
        public const string RECRUIT_GROUP = "temp_tutorial_recruit";
        public const string POSITION_GROUP = "temp_tutorial_position";

        internal static string GroupForFloor(int floor) => floor == 1 ? RECRUIT_GROUP : POSITION_GROUP;

        internal static bool IsAvailable(RunContent content)
        {
            return content.Units.Find(STARTER_ID) != null
                && content.Units.Find(RECRUIT_ID) != null
                && content.Groups.Find(RECRUIT_GROUP)?.Kind == GroupKind.Tutorial
                && content.Groups.Find(POSITION_GROUP)?.Kind == GroupKind.Tutorial;
        }
    }
}
