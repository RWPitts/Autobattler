using System.Collections.Generic;
using System.Linq;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>
    /// The move preview's shapes, one of each kind, from the real unit assets: a guard, a lane, a row, an area around the
    /// first target, a back-row trigger, a charge, a single target and a move with no shape. The player is team A: rows
    /// 0 (back) to 2 (front); the enemy stands on rows 3 (front) to 5 (back).
    /// </summary>
    public class MoveShapeTests
    {
        private const string CATALOG_PATH = "Assets/Data/Practice/Temp_UnitCatalog.asset";
        private static readonly MoveForm BRANCH_A = new MoveForm(PromotionBranch.First, false);
        private static readonly MoveForm BRANCH_B = new MoveForm(PromotionBranch.Second, false);
        private static readonly UnitDefinition DUMMY = new UnitDefinition("Dummy", maxHp: 1000, attackDamage: 1);

        private UnitCatalogAsset catalog;

        [SetUp]
        public void Load()
        {
            catalog = AssetDatabase.LoadAssetAtPath<UnitCatalogAsset>(CATALOG_PATH);
        }

        private UnitPlacement Unit(string name, MoveForm form, int column, int row)
        {
            return new UnitPlacement(catalog.DefinitionOf("unit." + name + ".name", form), 1, new Cell(column, row));
        }

        private static UnitPlacement Dummy(int column, int row)
        {
            return new UnitPlacement(DUMMY, 1, new Cell(column, row));
        }

        private static TeamSetup TeamOf(params UnitPlacement[] placements)
        {
            return new TeamSetup(placements);
        }

        private static Cell[] Cells(params (int column, int row)[] cells)
        {
            return cells.Select(c => new Cell(c.column, c.row)).ToArray();
        }

        private static Cell[] Row(int row)
        {
            return Enumerable.Range(0, SimulationRules.COLUMNS).Select(column => new Cell(column, row)).ToArray();
        }

        private static HashSet<Cell> ShapeOf(TeamSetup player, TeamSetup enemy, int column, int row)
        {
            return MoveShape.CellsOf(player, enemy, new Cell(column, row));
        }

        [Test]
        public void AGuardCoversTheNearestAllyBehindItAndABulwarkTheWholeLaneBehind()
        {
            TeamSetup enemy = TeamOf(Dummy(3, 3));
            TeamSetup guard = TeamOf(Unit("shieldbearer", MoveForm.Base, 3, 2), Dummy(3, 1), Dummy(3, 0));
            TeamSetup bulwark = TeamOf(Unit("shieldbearer", BRANCH_B, 3, 2), Dummy(3, 1), Dummy(3, 0));

            Assert.That(ShapeOf(guard, enemy, 3, 2), Is.EquivalentTo(Cells((3, 1))));
            Assert.That(ShapeOf(bulwark, enemy, 3, 2), Is.EquivalentTo(Cells((3, 1), (3, 0))));
        }

        [Test]
        public void ALightningBoltCoversItsTargetsLaneAndAStormLanceItsOwnLane()
        {
            TeamSetup enemy = TeamOf(Dummy(3, 3), Dummy(1, 5));
            TeamSetup bolt = TeamOf(Unit("stormcaller", MoveForm.Base, 1, 0));
            TeamSetup lance = TeamOf(Unit("stormcaller", BRANCH_B, 1, 0));

            Assert.That(ShapeOf(bolt, enemy, 1, 0), Is.EquivalentTo(Cells((3, 3), (3, 4), (3, 5))), "the nearest enemy's lane, on the enemy's half");
            Assert.That(ShapeOf(lance, enemy, 1, 0), Is.EquivalentTo(Cells((1, 3), (1, 4), (1, 5))));
        }

        [Test]
        public void AVolleyCoversItsTargetsRowAndPlungingFireTheEnemyBackRow()
        {
            TeamSetup enemy = TeamOf(Dummy(3, 3), Dummy(5, 5));
            TeamSetup volley = TeamOf(Unit("longbow", MoveForm.Base, 3, 0));
            TeamSetup plunging = TeamOf(Unit("longbow", BRANCH_B, 3, 0));

            Assert.That(ShapeOf(volley, enemy, 3, 0), Is.EquivalentTo(Row(3)));
            Assert.That(ShapeOf(plunging, enemy, 3, 0), Is.EquivalentTo(Row(5)));
        }

        [Test]
        public void AFireballCoversTheCellsAroundItsFirstTarget()
        {
            TeamSetup player = TeamOf(Unit("pyromancer", MoveForm.Base, 3, 1));
            TeamSetup enemy = TeamOf(Dummy(3, 3));

            Assert.That(ShapeOf(player, enemy, 3, 1), Is.EquivalentTo(Cells((2, 3), (3, 3), (4, 3), (2, 4), (3, 4), (4, 4))),
                "the ring around the target, kept on the enemy's half");
        }

        [Test]
        public void ATripwireCoversItsOwnBackRow()
        {
            TeamSetup player = TeamOf(Unit("trapper", BRANCH_A, 3, 1));
            TeamSetup enemy = TeamOf(Dummy(3, 3));

            Assert.That(ShapeOf(player, enemy, 3, 1), Is.EquivalentTo(Row(0)));
        }

        [Test]
        public void ARaiderCoversItsChargePathToTheCellBeforeTheFirstEnemyInTheEdgeLane()
        {
            TeamSetup player = TeamOf(Unit("raider", MoveForm.Base, 1, 1));
            TeamSetup enemy = TeamOf(Dummy(0, 4));

            Assert.That(ShapeOf(player, enemy, 1, 1), Is.EquivalentTo(Cells((0, 1), (0, 2), (0, 3))));
        }

        [Test]
        public void AnEnemyMoveCoversThePlayersHalf()
        {
            TeamSetup player = TeamOf(Dummy(2, 2));
            TeamSetup enemy = TeamOf(Unit("stormcaller", MoveForm.Base, 2, 5));

            Assert.That(ShapeOf(player, enemy, 2, 5), Is.EquivalentTo(Cells((2, 0), (2, 1), (2, 2))));
        }

        [Test]
        public void ASingleTargetMoveCoversItsFirstTargetsCell()
        {
            TeamSetup player = TeamOf(Unit("cultist", MoveForm.Base, 3, 1));
            TeamSetup enemy = TeamOf(Dummy(4, 3), Dummy(0, 5));

            Assert.That(ShapeOf(player, enemy, 3, 1), Is.EquivalentTo(Cells((4, 3))));
        }

        [Test]
        public void APickpocketCoversNothing()
        {
            TeamSetup player = TeamOf(Unit("cutpurse", MoveForm.Base, 3, 2));
            TeamSetup enemy = TeamOf(Dummy(3, 3));

            Assert.That(ShapeOf(player, enemy, 3, 2), Is.Empty);
        }

        [Test]
        public void AnEmptyCellCoversNothing()
        {
            Assert.That(ShapeOf(TeamOf(Dummy(3, 2)), TeamOf(Dummy(3, 3)), 0, 0), Is.Empty);
        }
    }
}
