using System;
using System.IO;
using System.Text.RegularExpressions;
using Autobattler.Run;
using NUnit.Framework;

namespace Autobattler.Tests
{
    /// <summary>Every leader and boon has a name and a one-line description in Text.csv, keyed by its snake_case name (leader.banner_bearer.name).</summary>
    public class LeaderBoonTextTests
    {
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";

        private GameTextTable table;

        [SetUp]
        public void LoadText()
        {
            table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));
        }

        [Test]
        public void EveryLeaderHasANameAndALine()
        {
            foreach (LeaderKind leader in Enum.GetValues(typeof(LeaderKind)))
            {
                AssertHasNameAndLine("leader." + SnakeCase(leader.ToString()));
            }
        }

        [Test]
        public void EveryBoonHasANameAndALine()
        {
            foreach (BoonKind boon in BoonKinds.ALL)
            {
                AssertHasNameAndLine("boon." + SnakeCase(boon.ToString()));
            }
        }

        private void AssertHasNameAndLine(string prefix)
        {
            Assert.IsFalse(table.Get(prefix + ".name", "en").StartsWith("#"), "No name for " + prefix);
            Assert.IsFalse(table.Get(prefix + ".line", "en").StartsWith("#"), "No line for " + prefix);
        }

        private static string SnakeCase(string name)
        {
            return Regex.Replace(name, "(?<=[a-z])([A-Z])", "_$1").ToLowerInvariant();
        }
    }
}
