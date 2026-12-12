using NUnit.Framework;

namespace Autobattler.Tests
{
    /// <summary>The tag a claimed unit carries and the training line: one level reads singular, several plural, and the real number shows.</summary>
    public class BonusTextTests
    {
        [SetUp]
        public void ReadTheTextFileAgain()
        {
            GameText.Reload();
        }

        [Test]
        public void OneBonusLevelReadsSingular()
        {
            Assert.That(BonusText.Tag(1), Is.EqualTo("+1 level"));
        }

        [TestCase(2, "+2 levels")]
        [TestCase(3, "+3 levels")]
        [TestCase(4, "+4 levels")]
        public void SeveralBonusLevelsShowTheRealNumberInPlural(int levels, string expected)
        {
            Assert.That(BonusText.Tag(levels), Is.EqualTo(expected));
        }

        [TestCase(50, "+50% training")]
        [TestCase(100, "+100% training")]
        [TestCase(200, "+200% training")]
        public void TheTrainingLineShowsThePercent(int percent, string expected)
        {
            Assert.That(BonusText.Training(percent), Is.EqualTo(expected));
        }

        [Test]
        public void NoTextKeyIsMissing()
        {
            Assert.That(BonusText.Tag(1), Does.Not.StartWith("#"));
            Assert.That(BonusText.Tag(2), Does.Not.StartWith("#"));
            Assert.That(BonusText.Training(50), Does.Not.StartWith("#"));
        }
    }
}
