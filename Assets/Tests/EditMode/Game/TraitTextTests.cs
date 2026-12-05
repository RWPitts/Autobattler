using System.IO;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Tests
{
    /// <summary>
    /// Checks the traits' words: every trait has a name and a line per breakpoint in Text.csv whose placeholders take
    /// its numbers, the panel's own texts exist, and the unit card shows origin and class (only the class without an origin).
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
        public void EveryTraitHasANameAndALinePerBreakpoint()
        {
            foreach (Trait trait in TraitList.AllTraits)
            {
                AssertHasText(TraitText.NameKeyOf(trait));
                for (int i = 0; i < Trait.BREAKPOINT_COUNT; i++)
                {
                    AssertHasText(TraitText.BreakpointKeyOf(trait, i));
                    string line = TraitText.BreakpointLine(trait, i, English);
                    StringAssert.DoesNotContain("{", line, "Unfilled placeholder in " + TraitText.BreakpointKeyOf(trait, i));
                }
            }
        }

        [Test]
        public void TheBreakpointNumbersComeFromTheRules()
        {
            StringAssert.Contains(TraitRules.WIZARD_START_MANA.ToString(), TraitText.BreakpointLine(Trait.Of(UnitClass.Wizard), 0, English));
            string freezeSeconds = (TraitRules.FROSTBORN_FREEZE_TICKS / (float)SimulationRules.TICKS_PER_SECOND).ToString(System.Globalization.CultureInfo.InvariantCulture);
            StringAssert.Contains(freezeSeconds, TraitText.BreakpointLine(Trait.Of(UnitOrigin.Frostborn), 1, English));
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
