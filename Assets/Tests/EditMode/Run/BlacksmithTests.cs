using System.Collections.Generic;
using System.Linq;
using Autobattler.Simulation;
using NUnit.Framework;
using static Autobattler.Run.Tests.RunTestPlay;

namespace Autobattler.Run.Tests
{
    /// <summary>The blacksmith: where it sits on the map, the combined pieces, Combine, Sacrifice, leaving, and its save.</summary>
    public class BlacksmithTests
    {
        private const int FIRST_SEED = -100;
        private const int SEED_COUNT = 600;

        private static readonly RunContent Content = RunTestContent.Create(QuietEvent());
        private static readonly OwnedGear Blade = new OwnedGear(RunTestContent.BLADE);
        private static readonly OwnedGear MasterBlade = new OwnedGear(RunTestContent.BLADE, true);
        private static readonly OwnedGear Mail = new OwnedGear(RunTestContent.MAIL);
        private static readonly OwnedGear Charm = new OwnedGear(RunTestContent.CHARM);
        private static readonly OwnedGear BladeAndMail = OwnedGear.Combined(RunTestContent.BLADE, RunTestContent.MAIL);

        private static RunState AtBlacksmith(int gold = 10)
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 1);
            GoTo(run, StopType.Blacksmith);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Blacksmith));
            run.Prep.SpendGold(run.Prep.Gold);
            run.Prep.AddGold(gold);
            return run;
        }

        private static GearLocation Armory(int index)
        {
            return GearLocation.InArmory(index);
        }

        private static GearLocation Worn(int bench, int index)
        {
            return GearLocation.Worn(Slot.Bench(bench), index);
        }

        private static void AddGear(RunState run, params OwnedGear[] pieces)
        {
            foreach (OwnedGear piece in pieces)
            {
                run.Prep.AddGear(piece);
            }
        }

        private static GearCatalogEntry Entry(OwnedGear piece)
        {
            return Content.Gear.Find(piece);
        }

        // The map

        [Test]
        public void EveryMapHasOneOrTwoBlacksmithsOnFloorsFourToTwelve()
        {
            var counts = new HashSet<int>();
            for (int seed = FIRST_SEED; seed < FIRST_SEED + SEED_COUNT; seed++)
            {
                ActMap map = ActMapGenerator.Generate(seed, Content);
                int count = 0;
                for (int floor = 1; floor <= map.FloorCount; floor++)
                {
                    foreach (MapStop stop in map.Floor(floor).Where(stop => stop.Type == StopType.Blacksmith))
                    {
                        Assert.That(floor, Is.InRange(RunRules.BLACKSMITH_FIRST_FLOOR, RunRules.BLACKSMITH_LAST_FLOOR), "seed " + seed);
                        Assert.That(stop.GroupId, Is.Null.Or.Empty, "seed " + seed);
                        count++;
                    }
                }

                Assert.That(count, Is.InRange(RunRules.MIN_BLACKSMITHS, RunRules.MAX_BLACKSMITHS), "seed " + seed);
                Assert.That(MapChecker.BlacksmithsInRange(map), Is.True, "seed " + seed);
                Assert.That(MapChecker.IsValid(map), Is.True, "seed " + seed);
                counts.Add(count);
            }

            Assert.That(counts, Is.EquivalentTo(new[] { 1, 2 }), "both counts should turn up over many seeds");
        }

        [Test]
        public void ArrivingAtABlacksmithSetsItsPhaseAndLeavingReturnsToTheMap()
        {
            RunState run = AtBlacksmith();
            Assert.That(run.LeaveMerchant(), Is.EqualTo(RunResult.WrongPhase));

            Assert.That(run.LeaveBlacksmith(), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChooseStop));
            Assert.That(run.LeaveBlacksmith(), Is.EqualTo(RunResult.WrongPhase));
        }

        // The combined pieces

        [Test]
        public void EveryPairOfNormalPiecesHasACombinedPieceWithBothBuffs()
        {
            Assert.That(Content.Gear.CombinedEntries.Count, Is.EqualTo(3), "blade+blade, blade+mail, mail+mail");
            foreach (GearCatalogEntry entry in Content.Gear.CombinedEntries)
            {
                Assert.That(entry.Kind, Is.EqualTo(GearKind.Combined));
                Assert.That(entry.Piece.Buffs.Count, Is.EqualTo(2));
                Assert.That(Content.Gear.Find(entry.Owned), Is.SameAs(entry));
                Assert.That(entry.Id, Is.EqualTo(GearCatalog.CombinedNameKey(entry.Owned.Id, entry.Owned.SecondId)));
            }

            GearCatalogEntry bladeAndMail = Entry(BladeAndMail);
            Assert.That(bladeAndMail.Piece.Buffs.Select(buff => buff.Stat), Is.EquivalentTo(new[] { GearStat.AttackDamage, GearStat.MaxHp }));
            Assert.That(bladeAndMail.Id, Is.EqualTo("gear.combined.test.blade.test.mail.name"));
            Assert.That(Content.Gear.Entries, Has.No.Member(bladeAndMail), "combined pieces are never handed out");
        }

        [Test]
        public void ACombinedPieceIsTheSameWhicheverPieceComesFirst()
        {
            OwnedGear mailAndBlade = OwnedGear.Combined(RunTestContent.MAIL, RunTestContent.BLADE);

            Assert.That(mailAndBlade, Is.EqualTo(BladeAndMail));
            Assert.That(mailAndBlade.GetHashCode(), Is.EqualTo(BladeAndMail.GetHashCode()));
            Assert.That(mailAndBlade.Id, Is.EqualTo(RunTestContent.BLADE));
            Assert.That(mailAndBlade.SecondId, Is.EqualTo(RunTestContent.MAIL));
            Assert.That(BladeAndMail, Is.Not.EqualTo(Blade));
            Assert.That(Blade.IsCombined, Is.False);
            Assert.That(GearCatalog.CombinedNameKey(RunTestContent.MAIL, RunTestContent.BLADE), Is.EqualTo(Entry(BladeAndMail).Id));
        }

        [Test]
        public void MasterworkAndAbilityPiecesHaveNoCombinedPiece()
        {
            Assert.That(Content.Gear.Find(OwnedGear.Combined(RunTestContent.BLADE, RunTestContent.CHARM)), Is.Null);
        }

        [Test]
        public void ACombinedPieceSellsForHalfOfItsTwoPiecesPrices()
        {
            Assert.That(Entry(BladeAndMail).SellPrice, Is.EqualTo((Entry(Blade).Price + Entry(Mail).Price) / 2));
            RunState run = AtBlacksmith(0);
            AddGear(run, BladeAndMail);

            Assert.That(run.Prep.SellGear(0), Is.EqualTo(PrepResult.Ok));

            Assert.That(run.Prep.Gold, Is.EqualTo(3));
            Assert.That(run.Prep.Armory.Pieces, Is.Empty);
        }

        // Combine

        [Test]
        public void CombiningTwoArmoryPiecesCostsGoldAndKeepsTheFirstPiecesPlace()
        {
            RunState run = AtBlacksmith();
            AddGear(run, Blade, Charm, Mail);
            int version = run.Version;

            Assert.That(run.Combine(Armory(2), Armory(0)), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Gold, Is.EqualTo(10 - RunRules.COMBINE_COST));
            Assert.That(run.Prep.Armory.Pieces, Is.EqualTo(new[] { Charm, BladeAndMail }));
            Assert.That(run.Version, Is.GreaterThan(version));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Blacksmith), "the player may keep working");
        }

        [Test]
        public void CombiningAWornPieceWithAnArmoryPiecePutsTheNewPieceOnTheUnit()
        {
            RunState run = AtBlacksmith();
            OwnedUnit unit = PlaceUnit(run, Slot.Bench(0));
            unit.Wear(Blade);
            AddGear(run, Blade);
            bool prepChanged = false;
            run.Prep.OnChanged += () => prepChanged = true;

            Assert.That(run.Combine(Worn(0, 0), Armory(0)), Is.EqualTo(RunResult.Ok));

            Assert.That(unit.Gear, Is.EqualTo(new[] { OwnedGear.Combined(RunTestContent.BLADE, RunTestContent.BLADE) }));
            Assert.That(run.Prep.Armory.Pieces, Is.Empty);
            Assert.That(prepChanged, Is.True);
        }

        [Test]
        public void CombiningAnArmoryPieceWithAWornPieceTakesThePieceOffTheUnit()
        {
            RunState run = AtBlacksmith();
            OwnedUnit unit = PlaceUnit(run, Slot.Bench(0));
            unit.Wear(Mail);
            AddGear(run, Blade);

            Assert.That(run.Combine(Armory(0), Worn(0, 0)), Is.EqualTo(RunResult.Ok));

            Assert.That(run.Prep.Armory.Pieces, Is.EqualTo(new[] { BladeAndMail }));
            Assert.That(unit.Gear, Is.Empty);
        }

        [Test]
        public void CombiningIsRefusedForPiecesThatAreNotNormal()
        {
            RunState run = AtBlacksmith();
            AddGear(run, Blade, MasterBlade, Charm, BladeAndMail);

            Assert.That(run.CheckCombine(Armory(0), Armory(1)), Is.EqualTo(RunResult.CannotCombine), "Masterwork");
            Assert.That(run.CheckCombine(Armory(2), Armory(0)), Is.EqualTo(RunResult.CannotCombine), "ability");
            Assert.That(run.Combine(Armory(0), Armory(3)), Is.EqualTo(RunResult.CannotCombine), "combined");

            Assert.That(run.Prep.Armory.Pieces, Is.EqualTo(new[] { Blade, MasterBlade, Charm, BladeAndMail }));
            Assert.That(run.Prep.Gold, Is.EqualTo(10));
        }

        [Test]
        public void CombiningIsRefusedForTheSamePieceMissingPiecesOrTooLittleGold()
        {
            RunState run = AtBlacksmith(RunRules.COMBINE_COST - 1);
            AddGear(run, Blade, Mail);
            PlaceUnit(run, Slot.Bench(0));

            Assert.That(run.Combine(Armory(0), Armory(0)), Is.EqualTo(RunResult.SameGear));
            Assert.That(run.Combine(Armory(0), Armory(2)), Is.EqualTo(RunResult.InvalidGear));
            Assert.That(run.Combine(Worn(0, 0), Armory(0)), Is.EqualTo(RunResult.InvalidGear), "the unit wears nothing");
            Assert.That(run.Combine(Worn(1, 0), Armory(0)), Is.EqualTo(RunResult.InvalidGear), "no unit there");
            Assert.That(run.Combine(GearLocation.Worn(Slot.Bench(RunRules.BENCH_SLOTS), 0), Armory(0)), Is.EqualTo(RunResult.InvalidGear));
            Assert.That(run.Combine(Armory(0), Armory(1)), Is.EqualTo(RunResult.NotEnoughGold));

            Assert.That(run.Prep.Armory.Pieces, Is.EqualTo(new[] { Blade, Mail }));
            Assert.That(run.Prep.Gold, Is.EqualTo(RunRules.COMBINE_COST - 1));
        }

        [Test]
        public void TheBlacksmithOnlyWorksAtABlacksmith()
        {
            RunState run = RunTestPlay.StartWithoutLeader(Content, 1);
            AddGear(run, Blade, Mail);
            run.Prep.AddGold(10);

            Assert.That(run.Combine(Armory(0), Armory(1)), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(run.Sacrifice(Armory(0), Armory(1)), Is.EqualTo(RunResult.WrongPhase));
            Assert.That(run.Prep.Armory.Pieces, Is.EqualTo(new[] { Blade, Mail }));
        }

        [Test]
        public void GearLocationsListTheArmoryThenEveryWornPieceWithItsPiece()
        {
            RunState run = AtBlacksmith();
            PlaceUnit(run, Slot.Bench(1)).Wear(Mail);
            PlaceUnit(run, Slot.Bench(3)).Wear(Charm);
            PlaceUnit(run, Slot.Bench(2));
            AddGear(run, Blade, MasterBlade);

            List<GearLocation> locations = run.GearLocations();

            Assert.That(locations, Is.EqualTo(new[] { Armory(0), Armory(1), Worn(1, 0), Worn(3, 0) }));
            Assert.That(locations.Select(location => run.GearAt(location)), Is.EqualTo(new OwnedGear?[] { Blade, MasterBlade, Mail, Charm }));
            Assert.That(run.GearAt(Worn(0, 0)), Is.Null);
            Assert.That(run.GearAt(Worn(2, 0)), Is.Null);
        }

        [Test]
        public void TheCombinedPieceIsAtTheFirstLocationOnceTheSecondIsTakenAway()
        {
            RunState run = AtBlacksmith();
            AddGear(run, Blade, Charm, Mail);

            Assert.That(run.Combine(Armory(2), Armory(0)), Is.EqualTo(RunResult.Ok));

            GearLocation made = Armory(2).AfterRemoving(Armory(0));
            Assert.That(made, Is.EqualTo(Armory(1)));
            Assert.That(run.GearAt(made), Is.EqualTo(BladeAndMail));
        }

        [Test]
        public void ALocationMovesUpOnlyWhenAnEarlierPieceOfTheSameListIsTakenAway()
        {
            Assert.That(Armory(0).AfterRemoving(Armory(2)), Is.EqualTo(Armory(0)), "a later piece");
            Assert.That(Worn(0, 1).AfterRemoving(Worn(0, 0)), Is.EqualTo(Worn(0, 0)), "an earlier piece of the same unit");
            Assert.That(Worn(0, 1).AfterRemoving(Worn(1, 0)), Is.EqualTo(Worn(0, 1)), "another unit's piece");
            Assert.That(Worn(0, 1).AfterRemoving(Armory(0)), Is.EqualTo(Worn(0, 1)), "an Armory piece");
            Assert.That(Armory(1).AfterRemoving(Worn(0, 0)), Is.EqualTo(Armory(1)), "a worn piece");
        }

        // Sacrifice

        [Test]
        public void SacrificingAnyTwoPiecesGivesOneNormalPieceInTheFirstPiecesPlace()
        {
            RunState run = AtBlacksmith();
            OwnedUnit unit = PlaceUnit(run, Slot.Bench(0));
            unit.Wear(Charm);
            AddGear(run, MasterBlade, BladeAndMail);

            Assert.That(run.Sacrifice(Worn(0, 0), Armory(0)), Is.EqualTo(RunResult.Ok));

            Assert.That(unit.Gear.Count, Is.EqualTo(1));
            Assert.That(Entry(unit.Gear[0]).Kind, Is.EqualTo(GearKind.Normal));
            Assert.That(run.Prep.Armory.Pieces, Is.EqualTo(new[] { BladeAndMail }));
            Assert.That(run.Prep.Gold, Is.EqualTo(10), "sacrificing is free");

            AddGear(run, Charm);
            Assert.That(run.Sacrifice(Armory(0), Armory(1)), Is.EqualTo(RunResult.Ok), "a combined and an ability piece");
            Assert.That(run.Prep.Armory.Pieces.Count, Is.EqualTo(1));
            Assert.That(Entry(run.Prep.Armory.Pieces[0]).Kind, Is.EqualTo(GearKind.Normal));
        }

        [Test]
        public void SacrificingIsRefusedForTheSamePieceOrAMissingOne()
        {
            RunState run = AtBlacksmith();
            AddGear(run, Blade);

            Assert.That(run.Sacrifice(Armory(0), Armory(0)), Is.EqualTo(RunResult.SameGear));
            Assert.That(run.CheckSacrifice(Armory(0), Armory(1)), Is.EqualTo(RunResult.InvalidGear));
            Assert.That(run.Prep.Armory.Pieces, Is.EqualTo(new[] { Blade }));
        }

        [Test]
        public void TheSameSeedSacrificesForTheSamePiece()
        {
            RunState first = AtBlacksmith();
            RunState second = AtBlacksmith();
            AddGear(first, Blade, Mail);
            AddGear(second, Blade, Mail);

            first.Sacrifice(Armory(0), Armory(1));
            second.Sacrifice(Armory(0), Armory(1));

            Assert.That(second.Prep.Armory.Pieces, Is.EqualTo(first.Prep.Armory.Pieces));
        }

        // The fight and the save

        [Test]
        public void ACombinedPieceBringsBothBuffsToTheFight()
        {
            RunState run = AtBlacksmith();
            PlaceUnit(run, BoardSlot(0)).Wear(BladeAndMail);

            TeamSetup team = run.Prep.BuildTeam((id, form) => new UnitDefinition(id, 100, 10));

            GearPiece worn = team.Placements[0].Gear.Single();
            Assert.That(worn.Kind, Is.EqualTo(GearKind.Combined));
            Assert.That(worn.Buffs.Select(buff => buff.Stat), Is.EquivalentTo(new[] { GearStat.AttackDamage, GearStat.MaxHp }));
        }

        [Test]
        public void CombinedPiecesAndTheBlacksmithPhaseComeBackFromASave()
        {
            RunState run = AtBlacksmith();
            OwnedUnit unit = PlaceUnit(run, BoardSlot(1));
            unit.AddSlot();
            unit.Wear(BladeAndMail);
            unit.Wear(Blade);
            AddGear(run, OwnedGear.Combined(RunTestContent.MAIL, RunTestContent.MAIL), MasterBlade);

            RunState loaded = LoadFromJson(Content, Json(run));

            Assert.That(loaded.Phase, Is.EqualTo(RunPhase.Blacksmith));
            Assert.That(loaded.Prep.Roster.Get(BoardSlot(1)).Gear, Is.EqualTo(new[] { BladeAndMail, Blade }));
            Assert.That(loaded.Prep.Armory.Pieces, Is.EqualTo(run.Prep.Armory.Pieces));
            Assert.That(Json(loaded), Is.EqualTo(Json(run)));
            Assert.That(loaded.Combine(Armory(0), Armory(1)), Is.EqualTo(RunResult.CannotCombine), "still at the blacksmith");
        }

        [Test]
        public void ASaveWithAnImpossibleCombinedPieceIsRefused()
        {
            RunState run = AtBlacksmith();
            AddGear(run, Blade);

            foreach ((string second, bool masterwork) in new[] { ("gear.test.unknown", false), (RunTestContent.CHARM, false), (RunTestContent.MAIL, true) })
            {
                RunSaveData data = run.Save();
                data.prep.armoryMasterwork = new[] { masterwork };
                data.prep.armorySecondIds = new[] { second };
                Assert.Throws<RunSaveException>(() => RunState.Load(Content, data), second + (masterwork ? " (Masterwork)" : string.Empty));
            }

            RunSaveData missing = run.Save();
            missing.prep.armorySecondIds = null;
            Assert.Throws<RunSaveException>(() => RunState.Load(Content, missing), "the second ids are part of the save");
        }
    }
}
