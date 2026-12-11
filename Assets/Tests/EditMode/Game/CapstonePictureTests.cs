using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Autobattler.Tests
{
    /// <summary>Checks the capstone pictures' logic: the Snares trap markers, which statuses get a look, and the taunt loop's library entry.</summary>
    public class CapstonePictureTests
    {
        private const string LIBRARY_PATH = "Assets/Data/Effects/EffectLibrary.asset";

        private GameObject markersObject;
        private TrapMarkers markers;

        [SetUp]
        public void MakeMarkers()
        {
            markersObject = new GameObject("Trap markers");
            markers = markersObject.AddComponent<TrapMarkers>();
        }

        [TearDown]
        public void DropMarkers()
        {
            Object.DestroyImmediate(markersObject);
        }

        [Test]
        public void ASetTrapShowsOnItsCell()
        {
            markers.Set(new Cell(2, 1), Color.red);

            Assert.IsTrue(markers.Has(new Cell(2, 1)));
            Assert.IsFalse(markers.Has(new Cell(1, 2)));
            Assert.AreEqual(1, markers.Count);
        }

        [Test]
        public void ACellHoldsOneMarker()
        {
            markers.Set(new Cell(2, 1), Color.red);
            markers.Set(new Cell(2, 1), Color.blue);

            Assert.AreEqual(1, markers.Count);
            Assert.AreEqual(1, markersObject.transform.childCount);
        }

        [Test]
        public void ASprungTrapGoesAndOnlyItsOwn()
        {
            markers.Set(new Cell(2, 1), Color.red);
            markers.Set(new Cell(3, 1), Color.red);

            Assert.IsTrue(markers.Spring(new Cell(2, 1)));
            Assert.IsFalse(markers.Has(new Cell(2, 1)));
            Assert.IsTrue(markers.Has(new Cell(3, 1)));
            Assert.IsFalse(markers.Spring(new Cell(2, 1)), "A trap springs once.");
        }

        [Test]
        public void ClearTakesEveryTrapOffAndMarkersAreReused()
        {
            markers.Set(new Cell(2, 1), Color.red);
            markers.Set(new Cell(3, 1), Color.blue);
            markers.Clear();

            Assert.AreEqual(0, markers.Count);
            markers.Set(new Cell(4, 2), Color.red);
            Assert.AreEqual(2, markersObject.transform.childCount, "A cleared marker is used again.");
        }

        [Test]
        public void TauntHasALookAndCurseOnlyTints()
        {
            Assert.IsTrue(BattleEffects.HasLook(StatusKind.Taunt));
            Assert.IsFalse(BattleEffects.HasLook(StatusKind.Curse));
        }

        [Test]
        public void TheTauntLoopIsInTheLibrary()
        {
            var library = AssetDatabase.LoadAssetAtPath<EffectLibrary>(LIBRARY_PATH);
            Assert.IsNotNull(library, "Missing " + LIBRARY_PATH);
            Assert.IsTrue(library.TryGet(EffectNames.TAUNT, out EffectEntry taunt), "Missing the library entry " + EffectNames.TAUNT);
            Assert.IsTrue(taunt.Loop, "The taunt look must loop until the taunt ends.");
            Assert.IsTrue(library.Contains(EffectNames.TRAP_SNAP), "Missing the library entry " + EffectNames.TRAP_SNAP);
        }
    }
}
