using System;
using System.IO;
using System.Text.RegularExpressions;
using Autobattler.Run;
using NUnit.Framework;

namespace Autobattler.Tests
{
    /// <summary>Checks that the prep screen's player-facing text is all in Text.csv.</summary>
    public class PrepTextTests
    {
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";
        private const string GAME_CODE_FOLDER = "Assets/Scripts/Game";

        private GameTextTable table;

        [SetUp]
        public void LoadText()
        {
            table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));
        }

        [Test]
        public void EveryRefusalHasAMessageOrNothingToSay()
        {
            foreach (PrepResult result in Enum.GetValues(typeof(PrepResult)))
            {
                string key = PrepMessages.KeyFor(result);
                if (key != null)
                {
                    AssertHasText(key);
                }
            }

            Assert.IsNull(PrepMessages.KeyFor(PrepResult.Ok));
            Assert.IsNotNull(PrepMessages.KeyFor(PrepResult.NotEnoughGold));
            Assert.IsNotNull(PrepMessages.KeyFor(PrepResult.BenchFull));
            Assert.IsNotNull(PrepMessages.KeyFor(PrepResult.BoardFull));
        }

        [Test]
        public void PromotionRefusalsSayWhatWentWrong()
        {
            PrepResult[] refusals = { PrepResult.NotPromotable, PrepResult.AlreadyPromoted, PrepResult.NoSuchOption };
            foreach (PrepResult result in refusals)
            {
                Assert.AreNotEqual("prep.error.invalid", PrepMessages.KeyFor(result), result.ToString());
            }
        }

        [Test]
        public void EveryClassHasAName()
        {
            foreach (UnitClass unitClass in Enum.GetValues(typeof(UnitClass)))
            {
                AssertHasText(ClassText.KeyOf(unitClass));
            }
        }

        [Test]
        public void EveryTextKeyWrittenInTheGameCodeExists()
        {
            var keyPattern = new Regex("\"([a-z][a-z0-9_]*(\\.[a-z0-9_]+)+)\"");
            int found = 0;

            foreach (string file in Directory.GetFiles(GAME_CODE_FOLDER, "*.cs", SearchOption.AllDirectories))
            {
                foreach (Match match in keyPattern.Matches(File.ReadAllText(file)))
                {
                    AssertHasText(match.Groups[1].Value, Path.GetFileName(file));
                    found++;
                }
            }

            Assert.Greater(found, 40, "The scan found suspiciously few text keys.");
        }

        private void AssertHasText(string key, string where = "")
        {
            Assert.IsFalse(table.Get(key, "en").StartsWith("#"), "No text for " + key + " " + where);
        }
    }
}
