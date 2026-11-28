using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autobattler.Run;
using Autobattler.Simulation;
using NUnit.Framework;
using UnityEditor;

namespace Autobattler.Tests
{
    /// <summary>
    /// The Shieldbearer's, Stormcaller's and Nightblade's promotion branches as their assets hold them: each branch and
    /// each mastery plays differently from the form before it, and every key the forms name is in Text.csv. Each form
    /// fights on a stand-in body that reaches the whole board, so only the walkers in a test walk.
    /// </summary>
    public class PromotionBranchTests
    {
        private const string UNITS_FOLDER = "Assets/Data/Units/";
        private const string TEXT_PATH = "Assets/StreamingAssets/Localization/Text.csv";
        private const int BIG_HP = 100000;
        private const int NEVER_FULL = 100000;
        private const int QUICK_MANA = 10;
        private const int BLAST = 91;
        private const int HUNT_MANA = 50;

        private static readonly MoveForm FIRST = new MoveForm(PromotionBranch.First, false);
        private static readonly MoveForm FIRST_MASTERED = new MoveForm(PromotionBranch.First, true);
        private static readonly MoveForm SECOND = new MoveForm(PromotionBranch.Second, false);
        private static readonly MoveForm SECOND_MASTERED = new MoveForm(PromotionBranch.Second, true);
        private static readonly MoveForm[] FORMS = { MoveForm.Base, FIRST, FIRST_MASTERED, SECOND, SECOND_MASTERED };

        private static UnitAsset Load(string unit)
        {
            string path = UNITS_FOLDER + "Temp_" + unit + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<UnitAsset>(path);
            Assert.IsNotNull(asset, "Missing " + path);
            return asset;
        }

        /// <summary>A body that reaches the whole board and never dies, carrying the unit form's move.</summary>
        private static UnitDefinition Body(string unit, MoveForm form, int maxMana = QUICK_MANA)
        {
            UnitDefinition definition = Load(unit).ToDefinition(form);
            return new UnitDefinition(definition.Name, BIG_HP, 1, attackRange: 6, critEvery: 0, maxMana: maxMana,
                ability: definition.Ability, passive: definition.Passive, passiveAmount: definition.PassiveAmount);
        }

        private static UnitDefinition Turret(int maxHp = BIG_HP)
        {
            return new UnitDefinition("Turret", maxHp, 1, attackRange: 6, critEvery: 0);
        }

        private static UnitDefinition Walker(int moveInterval)
        {
            return new UnitDefinition("Walker", BIG_HP, 1, moveInterval: moveInterval, critEvery: 0);
        }

        private static UnitDefinition Mender(int maxHp)
        {
            var mend = new AbilityDefinition("Mend", AbilityTargeting.MostHurtAlly, AbilityEffect.Heal(5));
            return new UnitDefinition("Mender", maxHp, 1, attackRange: 6, critEvery: 0, maxMana: NEVER_FULL, ability: mend);
        }

        private static UnitDefinition Blaster(int radius, AbilityArea area)
        {
            var blast = new AbilityDefinition("Blast", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, BLAST, radius, area));
            return new UnitDefinition("Blaster", BIG_HP, 1, attackRange: 6, critEvery: 0, maxMana: QUICK_MANA, ability: blast);
        }

        private static UnitPlacement Place(UnitDefinition definition, int column, int row)
        {
            return new UnitPlacement(definition, 1, new Cell(column, row));
        }

        private static BattleResult Fight(UnitPlacement[] teamA, params UnitPlacement[] teamB)
        {
            return BattleEngine.Simulate(1, new TeamSetup(teamA), new TeamSetup(teamB));
        }

        private static List<BattleEvent> Events(BattleResult result, BattleEventType type, int unitId)
        {
            return result.Events.Where(e => e.Type == type && e.UnitId == unitId).ToList();
        }

        private static int FirstCastTick(BattleResult result, int unitId)
        {
            return Events(result, BattleEventType.Cast, unitId).First().Tick;
        }

        // Shieldbearer: unit 0 guards turrets 1 (behind it in its lane), 2 (behind that, in the back row) and 3
        // (diagonally behind it); the enemy blaster (unit 4) casts on it.
        private static BattleResult GuardFight(MoveForm form, int radius, AbilityArea area)
        {
            return Fight(
                new[] { Place(Body("Shieldbearer", form), 3, 2), Place(Turret(), 3, 1), Place(Turret(), 3, 0), Place(Turret(), 2, 1) },
                Place(Blaster(radius, area), 3, 4));
        }

        private static int[] GuardedAtFirstBlast(BattleResult result)
        {
            int tick = FirstCastTick(result, 4);
            return Events(result, BattleEventType.Guarded, 0).Where(e => e.Tick == tick).Select(e => e.OtherUnitId).OrderBy(id => id).ToArray();
        }

        [Test]
        public void ShieldbearerSentinelGuardsTheBackRowAndWardenHitsBack()
        {
            Assert.That(GuardedAtFirstBlast(GuardFight(MoveForm.Base, 0, AbilityArea.Lane)), Is.EqualTo(new[] { 1 }), "base Guard: the ally just behind");
            Assert.That(GuardedAtFirstBlast(GuardFight(FIRST, 0, AbilityArea.Lane)), Is.EqualTo(new[] { 2 }), "Sentinel: the back-row ally");

            BattleResult sentinel = GuardFight(FIRST, 0, AbilityArea.Lane);
            BattleResult warden = GuardFight(FIRST_MASTERED, 0, AbilityArea.Lane);
            Assert.That(GuardedAtFirstBlast(warden), Is.EqualTo(new[] { 2 }));
            Assert.That(Events(warden, BattleEventType.Damaged, 4).Any(e => e.OtherUnitId == 0 && e.IsThorns), Is.True, "the Warden hits the blaster back");
            Assert.That(Events(sentinel, BattleEventType.Damaged, 4).Any(e => e.OtherUnitId == 0 && e.IsThorns), Is.False);
        }

        [Test]
        public void ShieldbearerBulwarkGuardsTheWholeLaneAndRampartTheDiagonals()
        {
            Assert.That(GuardedAtFirstBlast(GuardFight(SECOND, 0, AbilityArea.Lane)), Is.EqualTo(new[] { 1, 2 }), "Bulwark: everyone behind it in its lane");
            Assert.That(GuardedAtFirstBlast(GuardFight(SECOND, 1, AbilityArea.Radius)), Is.EqualTo(new[] { 1 }), "Bulwark: not the diagonal");
            Assert.That(GuardedAtFirstBlast(GuardFight(SECOND_MASTERED, 1, AbilityArea.Radius)), Is.EqualTo(new[] { 1, 3 }), "Rampart: the diagonal too");
        }

        // Stormcaller: walker 1 comes next to it early, walker 2 (unit 2) late; its mana never fills from fighting.
        private static int CastsAgainstWalkers(MoveForm form)
        {
            BattleResult result = Fight(
                new[] { Place(Body("Stormcaller", form, NEVER_FULL), 3, 0) },
                Place(Walker(10), 3, 3), Place(Walker(40), 5, 5));
            return Events(result, BattleEventType.Cast, 0).Count;
        }

        [Test]
        public void StormcallerLightningRodCastsWhenAnEnemyArrivesAndOverchargeForEachOne()
        {
            Assert.That(CastsAgainstWalkers(MoveForm.Base), Is.EqualTo(0), "base: only full mana casts");
            Assert.That(CastsAgainstWalkers(FIRST), Is.EqualTo(1), "Lightning Rod: the first enemy next to it");
            Assert.That(CastsAgainstWalkers(FIRST_MASTERED), Is.EqualTo(2), "Overcharge: each new enemy next to it");
        }

        // Stormcaller at (1, 0): its nearest enemy is unit 1 in lane 3; units 2 and 3 stand in its own lane 1, far away.
        private static BattleResult LaneFight(MoveForm form)
        {
            return Fight(new[] { Place(Body("Stormcaller", form), 1, 0) }, Place(Turret(), 3, 3), Place(Turret(), 1, 4), Place(Turret(), 1, 5));
        }

        [Test]
        public void StormcallerStormLanceFiresDownItsOwnLaneAndStormFrontRootsIt()
        {
            Assert.That(Events(LaneFight(MoveForm.Base), BattleEventType.Cast, 0).First().OtherUnitId, Is.EqualTo(1), "base: its current target");
            Assert.That(Events(LaneFight(SECOND), BattleEventType.Cast, 0).First().OtherUnitId, Is.InRange(2, 3), "Storm Lance: its own lane");

            int[] RootedAtFirstCast(BattleResult result)
            {
                int tick = FirstCastTick(result, 0);
                return result.Events.Where(e => e.Type == BattleEventType.StatusApplied && e.Tick == tick).Select(e => e.UnitId).OrderBy(id => id).ToArray();
            }

            Assert.That(RootedAtFirstCast(LaneFight(SECOND)), Is.Empty);
            Assert.That(RootedAtFirstCast(LaneFight(SECOND_MASTERED)), Is.EqualTo(new[] { 2, 3 }), "Storm Front: every enemy in the lane");
        }

        // Nightblade: a frail enemy healer (unit 1) in front, a back-liner (unit 2) behind.
        private static BattleResult HuntFight(MoveForm form)
        {
            return Fight(new[] { Place(Body("Nightblade", form, HUNT_MANA), 3, 0) }, Place(Mender(50), 3, 3), Place(Turret(), 2, 5));
        }

        [Test]
        public void NightbladeHuntLeapsOntoTheHealerAndDeathMarkLeapsAgainWhenItFalls()
        {
            Assert.That(Events(HuntFight(MoveForm.Base), BattleEventType.Cast, 0).First().OtherUnitId, Is.EqualTo(2), "base: the back line");
            Assert.That(Events(HuntFight(FIRST), BattleEventType.Cast, 0).First().OtherUnitId, Is.EqualTo(1), "Hunt: the healer");

            int[] hunt = Events(HuntFight(FIRST), BattleEventType.Cast, 0).Select(e => e.Tick).ToArray();
            int[] deathMark = Events(HuntFight(FIRST_MASTERED), BattleEventType.Cast, 0).Select(e => e.Tick).ToArray();
            Assert.That(deathMark[1] - deathMark[0], Is.LessThan(hunt[1] - hunt[0]), "Death Mark: the healer fell, so it goes again at once");
        }

        // Nightblade at (3, 0): the back-liner is unit 2 at (3, 5).
        private static BattleResult SwapFight(MoveForm form)
        {
            return Fight(new[] { Place(Body("Nightblade", form), 3, 0) }, Place(Turret(), 2, 3), Place(Turret(), 3, 5));
        }

        [Test]
        public void NightbladeShadowSwapPullsTheBackLinerInAndAmbushStunsIt()
        {
            bool PulledIn(BattleResult result) => Events(result, BattleEventType.Moved, 2).Any(e => e.To == new Cell(3, 0));
            Assert.That(PulledIn(SwapFight(MoveForm.Base)), Is.False, "base: it leaps, the target stays");
            Assert.That(PulledIn(SwapFight(SECOND)), Is.True, "Shadow Swap: the target lands in its cell");

            bool StunnedAtCast(BattleResult result)
            {
                int tick = FirstCastTick(result, 0);
                return Events(result, BattleEventType.StatusApplied, 2).Any(e => e.Tick == tick);
            }

            Assert.That(StunnedAtCast(SwapFight(SECOND)), Is.False);
            Assert.That(StunnedAtCast(SwapFight(SECOND_MASTERED)), Is.True, "Ambush: the swapped enemy is stunned");
        }

        [Test]
        public void EveryFormHasItsNameLineAndHintInText()
        {
            GameTextTable table = GameTextTable.Parse(File.ReadAllText(TEXT_PATH));
            string Text(string key) => table.Get(key, "en");

            foreach (string unit in new[] { "Shieldbearer", "Stormcaller", "Nightblade" })
            {
                UnitAsset asset = Load(unit);
                foreach (UnitPromotion promotion in new[] { asset.FirstPromotion, asset.SecondPromotion })
                {
                    Assert.That(promotion.Move.IsEmpty || promotion.Mastered.IsEmpty, Is.False, unit + ": both forms are filled");
                    Assert.That(Text(promotion.HintKey), Does.Not.StartWith("#"), unit + " hint " + promotion.HintKey);
                }

                foreach (MoveForm form in FORMS)
                {
                    UnitDefinition definition = asset.ToDefinition(form);
                    if (definition.Ability != null)
                    {
                        Assert.That(Text(definition.Ability.Name), Does.Not.StartWith("#"), unit + " " + form + " name");
                    }

                    string line = AbilitySummary.Build(definition, 1, Text);
                    Assert.That(line, Does.Not.Contain("#"), unit + " " + form + " line: " + line);
                }
            }
        }
    }
}
