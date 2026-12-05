using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    /// <summary>The simulation's class ids are the game's classes, so a class trait counts and acts on the units it means.</summary>
    public class ClassIdsTests
    {
        [Test]
        public void EachClassIdIsItsUnitClass()
        {
            Assert.That((int)UnitClass.Paladin, Is.EqualTo(ClassIds.PALADIN));
            Assert.That((int)UnitClass.Rogue, Is.EqualTo(ClassIds.ROGUE));
            Assert.That((int)UnitClass.Druid, Is.EqualTo(ClassIds.DRUID));
            Assert.That((int)UnitClass.Wizard, Is.EqualTo(ClassIds.WIZARD));
            Assert.That((int)UnitClass.Cleric, Is.EqualTo(ClassIds.CLERIC));
            Assert.That((int)UnitClass.Ranger, Is.EqualTo(ClassIds.RANGER));
            Assert.That((int)UnitClass.Warlock, Is.EqualTo(ClassIds.WARLOCK));
            Assert.That((int)UnitClass.Barbarian, Is.EqualTo(ClassIds.BARBARIAN));
        }
    }
}
