using System.Linq;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Autobattler.Tests
{
    /// <summary>
    /// Checks the looks of the Fireball, Cleave, Mend and Pickpocket second effects: the burning cells (kept by cell and team colour, ended by their
    /// last owner), the library entries behind each look, and the mana slow the mana bar shows.
    /// </summary>
    public class FightStatusLookTests
    {
        private const string LIBRARY_PATH = "Assets/Data/Effects/EffectLibrary.asset";
        private static readonly Cell CELL = new Cell(2, 1);

        private GameObject playerObject;
        private EffectPlayer player;
        private CellFireLooks fires;

        [SetUp]
        public void MakePlayer()
        {
            playerObject = new GameObject("Effect player");
            player = playerObject.AddComponent<EffectPlayer>();
            var serialized = new SerializedObject(player);
            serialized.FindProperty("library").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EffectLibrary>(LIBRARY_PATH);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            fires = new CellFireLooks(player);
        }

        [TearDown]
        public void DropPlayer()
        {
            Object.DestroyImmediate(playerObject);
        }

        private int PicturesShown()
        {
            return Enumerable.Range(0, playerObject.transform.childCount).Count(i => playerObject.transform.GetChild(i).gameObject.activeSelf);
        }

        [Test]
        public void ALitCellShowsItsFlamesAndEdge()
        {
            fires.Light(CELL, Color.red, 0);

            Assert.IsTrue(fires.Has(CELL, Color.red));
            Assert.IsFalse(fires.Has(CELL, Color.blue));
            Assert.IsFalse(fires.Has(new Cell(1, 2), Color.red));
            Assert.AreEqual(2, PicturesShown(), "the flames and the team-coloured edge");
        }

        [Test]
        public void LightingAFireAgainOnlyHandsItToTheNewOwner()
        {
            fires.Light(CELL, Color.red, 0);
            fires.Light(CELL, Color.red, 3);

            Assert.AreEqual(1, fires.Count);
            Assert.AreEqual(2, PicturesShown(), "no second picture");
            Assert.IsFalse(fires.End(CELL, 0), "the first owner no longer holds it");
            Assert.IsTrue(fires.End(CELL, 3));
            Assert.AreEqual(0, fires.Count);
        }

        [Test]
        public void BothSidesCanBurnTheSameCellAndEachEndsOnItsOwn()
        {
            fires.Light(CELL, Color.red, 0);
            fires.Light(CELL, Color.blue, 7);

            Assert.AreEqual(2, fires.Count);
            Assert.IsTrue(fires.End(CELL, 7));
            Assert.IsTrue(fires.Has(CELL, Color.red), "the other side's fire burns on");
            Assert.IsFalse(fires.Has(CELL, Color.blue));
        }

        [Test]
        public void AFireEndsOnlyOnItsOwnCellAndOwner()
        {
            fires.Light(CELL, Color.red, 0);

            Assert.IsFalse(fires.End(new Cell(3, 1), 0));
            Assert.IsFalse(fires.End(CELL, 5));
            Assert.AreEqual(1, fires.Count);
        }

        [Test]
        public void ClearPutsEveryFireOutAndItsPicturesGoAtTheNextAdvance()
        {
            fires.Light(CELL, Color.red, 0);
            fires.Light(new Cell(4, 2), Color.blue, 1);
            fires.Clear();
            player.Advance(0.5f);

            Assert.AreEqual(0, fires.Count);
            Assert.AreEqual(0, PicturesShown());
        }

        [Test]
        public void ABurningCellIsDrawnBelowTheUnitsBars()
        {
            fires.Light(CELL, Color.red, 0);
            player.Advance(0.1f);

            SpriteRenderer[] pictures = playerObject.GetComponentsInChildren<SpriteRenderer>();
            Assert.AreEqual(2, pictures.Length, "the flames and the team-coloured edge");
            foreach (SpriteRenderer picture in pictures)
            {
                Assert.IsTrue(picture.enabled);
                Assert.Less(picture.sortingOrder, UnitBars.DEFAULT_SORTING_ORDER, "the fire must not cover the HP and mana bars");
            }
        }

        [Test]
        public void ALoopStaysOnItsPlaceAndAnUnknownNameStartsNothing()
        {
            Assert.AreNotEqual(EffectPlayer.NO_HANDLE, player.Loop(EffectNames.CELL_FIRE, Vector3.zero, Color.red));
            Assert.AreEqual(EffectPlayer.NO_HANDLE, player.Loop("no_such_effect", Vector3.zero, Color.red));
        }

        [Test]
        public void EveryLookHasALibraryEntryThatLoopsAsItShould()
        {
            var library = AssetDatabase.LoadAssetAtPath<EffectLibrary>(LIBRARY_PATH);
            foreach (string name in new[] { EffectNames.CELL_FIRE, EffectNames.CELL_FIRE_EDGE, EffectNames.BURNING, EffectNames.CLEAVE_WIND })
            {
                Assert.IsTrue(library.TryGet(name, out EffectEntry loop), "Missing " + name);
                Assert.IsTrue(loop.Loop, name + " loops until it is stopped.");
            }

            Assert.IsTrue(library.TryGet(EffectNames.CLEANSE, out EffectEntry flash));
            Assert.IsFalse(flash.Loop, "the cleanse flash plays once");
            library.TryGet(EffectNames.CELL_FIRE, out EffectEntry flames);
            Assert.IsTrue(flames.BehindUnits, "the fire lies under the units on its cell");
            library.TryGet(EffectNames.CELL_FIRE_EDGE, out EffectEntry edge);
            Assert.IsTrue(edge.BehindUnits);
            Assert.AreEqual(1f, edge.TeamTint, "the edge takes the team colour");
        }

        [Test]
        public void ABurnPulseShowsTheBurnLookAndAPoisonPulseStillThePoisonOne()
        {
            BattleEvent burn = BattleEvent.Damaged(40, 1, 0, 20, false, DamageType.Magic, isBurn: true);
            BattleEvent poison = BattleEvent.Damaged(40, 1, 0, 20, false, DamageType.Magic, isPoison: true);

            Assert.IsTrue(burn.IsPulse && poison.IsPulse);
            Assert.AreEqual(NumberKind.Burn, BattleEffects.PulseNumberKind(burn));
            Assert.AreEqual(NumberKind.Poison, BattleEffects.PulseNumberKind(poison));
        }

        [Test]
        public void BurnAndPoisonNumbersOnOneUnitMergeApart()
        {
            var merger = new NumberMerger(0.3f, 1f);
            var unit = new object();

            MergeResult poison = merger.Add(unit, NumberKind.Poison, 10, false, 0f);
            MergeResult burn = merger.Add(unit, NumberKind.Burn, 20, false, 0.1f);
            MergeResult burnAgain = merger.Add(unit, NumberKind.Burn, 20, false, 0.2f);

            Assert.IsTrue(burn.IsNew, "a burn does not join the poison's number");
            Assert.AreEqual(10, poison.Number.Total);
            Assert.AreSame(burn.Number, burnAgain.Number);
            Assert.AreEqual(40, burnAgain.Number.Total);
        }

        [Test]
        public void TheManaSlowAndCleaveSpeedAreQuietStatuses()
        {
            Assert.IsFalse(BattleEffects.HasLook(StatusKind.ManaSlow), "a mana slow only colours the mana bar");
            Assert.IsFalse(BattleEffects.HasLook(StatusKind.CleaveSpeed), "its wind streak is started without a burst or a sound");
        }

        [Test]
        public void TheDisplayShowsAManaSlowUntilItEndsOrTheUnitGrowsBack()
        {
            var display = new UnitDisplayState(100, 40);
            Assert.IsFalse(display.IsManaSlowed);

            display.Apply(BattleEvent.StatusApplied(10, 0, 1, StatusKind.ManaSlow, 60));
            Assert.IsTrue(display.IsManaSlowed);
            display.Apply(BattleEvent.StatusEnded(70, 0, StatusKind.ManaSlow));
            Assert.IsFalse(display.IsManaSlowed);

            display.Apply(BattleEvent.StatusApplied(80, 0, 1, StatusKind.ManaSlow, 60));
            display.Apply(BattleEvent.Regrew(90, 0, 2, CELL, 50));
            Assert.IsFalse(display.IsManaSlowed, "a regrown unit starts clean");
        }
    }
}
