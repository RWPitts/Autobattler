using System.IO;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Tests
{
    /// <summary>
    /// Checks the origins' words: every origin has a name and a line per breakpoint in Text.csv whose placeholders take
    /// its numbers, the panel's own texts exist, classes have no breakpoint lines, and the unit card shows origin and class (only the class without an origin).
    /// </summary>
    public class TraitTextTests
    {
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";

        private GameTextTable table;

        [SetUp]
        public void Load()
        {
            table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));
        }

        [Test]
        public void EveryOriginHasANameAndALinePerBreakpoint()
        {
            foreach (UnitOrigin origin in TraitList.AllOrigins)
            {
                AssertHasText(TraitText.NameKeyOf(origin));
                for (int i = 0; i < TraitList.BREAKPOINT_COUNT; i++)
                {
                    AssertHasText(TraitText.BreakpointKeyOf(origin, i));
                    string line = TraitText.BreakpointLine(origin, i, English);
                    StringAssert.DoesNotContain("{", line, "Unfilled placeholder in " + TraitText.BreakpointKeyOf(origin, i));
                }
            }
        }

        [Test]
        public void TheBreakpointNumbersComeFromTheRules()
        {
            string freezeSeconds = (TraitRules.FROSTBORN_FREEZE_TICKS / (float)SimulationRules.TICKS_PER_SECOND).ToString(System.Globalization.CultureInfo.InvariantCulture);
            StringAssert.Contains(freezeSeconds, TraitText.BreakpointLine(UnitOrigin.Frostborn, 1, English));
            StringAssert.Contains(TraitRules.EMBERBORN_BURN_PER_PULSE.ToString(), TraitText.BreakpointLine(UnitOrigin.Emberborn, 0, English));
        }

        [Test]
        public void ClassesHaveNoBreakpointLines()
        {
            foreach (string name in new[] { "paladin", "cleric", "druid", "wizard", "ranger", "warlock", "barbarian", "rogue" })
            {
                Assert.IsTrue(table.Get("trait." + name + ".small", "en").StartsWith("#"), name + " small line is gone");
                Assert.IsTrue(table.Get("trait." + name + ".full", "en").StartsWith("#"), name + " full line is gone");
            }
        }

        [Test]
        public void ThePanelTextsExist()
        {
            foreach (string key in new[] { "trait.panel_title", "trait.hover_title", "trait.counting", "trait.out_of_reach", "trait.breakpoint_line", "trait.card_line", "trait.name_join" })
            {
                AssertHasText(key);
            }
        }

        [Test]
        public void TheCardLineShowsOriginAndClass()
        {
            Assert.AreEqual("Radiant Paladin", TraitText.CardLine(UnitOrigin.Radiant, UnitClass.Paladin, English));
        }

        [Test]
        public void AMonsterCardShowsOnlyItsClass()
        {
            Assert.AreEqual("Monster", TraitText.CardLine(UnitOrigin.None, UnitClass.Monster, English));
        }

        private string English(string key)
        {
            return table.Get(key, "en");
        }

        private void AssertHasText(string key)
        {
            Assert.IsFalse(table.Get(key, "en").StartsWith("#"), "No text for " + key);
        }
    }
}
