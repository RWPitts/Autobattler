using Autobattler.Run;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Autobattler.Tests
{
    public class ClassBandTests
    {
        [Test]
        public void ACopyTakesTheCardsClass()
        {
            var card = new VisualElement();
            var copy = new VisualElement();
            ClassBand.Show(card, UnitClass.Ranger);

            ClassBand.Copy(card, copy);

            Assert.IsTrue(copy.ClassListContains("class--ranger"));
        }

        [Test]
        public void ACopyDropsAClassTheCardNoLongerHas()
        {
            var card = new VisualElement();
            var copy = new VisualElement();
            ClassBand.Show(copy, UnitClass.Ranger);
            ClassBand.Show(card, UnitClass.Paladin);

            ClassBand.Copy(card, copy);

            Assert.IsFalse(copy.ClassListContains("class--ranger"));
            Assert.IsTrue(copy.ClassListContains("class--paladin"));
        }
    }
}
