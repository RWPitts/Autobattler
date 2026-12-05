using System;
using Autobattler.Run;
using NUnit.Framework;

namespace Autobattler.Tests
{
    /// <summary>The names, lines and pictures of Recruit die faces: a Gilded face names its class, the other special kinds never do, and every text exists.</summary>
    public class FaceTextTests
    {
        private static readonly FaceKind[] SpecialKinds = { FaceKind.Gilded, FaceKind.Wild, FaceKind.Gold, FaceKind.Gear, FaceKind.Echo };
        private static readonly FaceKind[] KindsWithoutClass = { FaceKind.Wild, FaceKind.Gold, FaceKind.Gear, FaceKind.Echo };

        [SetUp]
        public void ReadTheTextFileAgain()
        {
            GameText.Reload();
        }

        [Test]
        public void AGildedFaceIsNamedGildedAndItsClass()
        {
            foreach (UnitClass unitClass in Enum.GetValues(typeof(UnitClass)))
            {
                string name = FaceText.NameOf(DieFace.Of(FaceKind.Gilded, unitClass));

                Assert.That(name, Is.EqualTo(GameText.Format("dice.face.gilded.name", ClassText.NameOf(unitClass))));
                Assert.That(name, Does.Contain(ClassText.NameOf(unitClass)));
            }
        }

        [Test]
        public void AClassFaceIsNamedByItsClass()
        {
            Assert.That(FaceText.NameOf(DieFace.Of(UnitClass.Paladin)), Is.EqualTo(ClassText.NameOf(UnitClass.Paladin)));
        }

        [Test]
        public void GoldGearWildAndEchoFacesNameNoClass()
        {
            foreach (FaceKind kind in KindsWithoutClass)
            {
                foreach (UnitClass unitClass in Enum.GetValues(typeof(UnitClass)))
                {
                    string name = FaceText.NameOf(DieFace.Of(kind, unitClass));

                    Assert.That(name, Does.Not.Contain(ClassText.NameOf(unitClass)), kind + " " + unitClass);
                    Assert.That(name, Is.EqualTo(FaceText.KindName(kind)), kind.ToString());
                }
            }
        }

        [Test]
        public void EverySpecialKindHasANameALineAPlacerTitleAndAPictureOrAFrame()
        {
            foreach (FaceKind kind in SpecialKinds)
            {
                Assert.That(FaceText.KindName(kind), Does.Not.StartWith("#"), kind.ToString());
                Assert.That(FaceText.LineOf(kind, null), Does.Not.StartWith("#"), kind.ToString());
                Assert.That(GameText.Get("face_placer.title." + kind.ToString().ToLowerInvariant()), Does.Not.StartWith("#"), kind.ToString());
                Assert.That(FaceLook.ArtClassOf(kind) != null, Is.EqualTo(kind != FaceKind.Gilded), kind.ToString());
            }

            Assert.That(FaceLook.ArtClassOf(FaceKind.Class), Is.Null);
        }

        [Test]
        public void TheGoldLineCountsTheRunsGold()
        {
            var bonuses = new RunBonuses();
            string line = FaceText.LineOf(FaceKind.Gold, bonuses);

            Assert.That(line, Does.Contain(bonuses.GoldFaceGold.ToString()));
            Assert.That(line, Does.Contain((bonuses.GoldFaceGold + RunRules.GOLD_FACE_COMBO_GOLD).ToString()));
        }
    }
}
