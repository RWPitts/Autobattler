using Autobattler.Simulation;
using NUnit.Framework;

namespace Autobattler.Run.Tests
{
    /// <summary>
    /// The "does nothing on this unit" rule: move power on a move with no amount, starting mana and the mana-only ability pieces
    /// on a passive move, and a combined piece only when both its buffs do nothing. And the "Once a fight" tag: a "move fires"
    /// piece on a passive that acts once a fight.
    /// </summary>
    public class GearUseTests
    {
        private static readonly GearPiece Runestone = Normal(GearStat.MovePower);
        private static readonly GearPiece ManaVial = Normal(GearStat.StartingMana);
        private static readonly GearPiece IronSword = Normal(GearStat.AttackDamage);
        private static readonly GearPiece Bloodhorn = AbilityPiece(GearTrigger.LandsKill, GearEffect.GainHalfMana);
        private static readonly GearPiece Mirror = AbilityPiece(GearTrigger.FirstBelowHalfHp, GearEffect.FillMana);
        private static readonly GearPiece Lantern = AbilityPiece(GearTrigger.AdjacentAllyFalls, GearEffect.ShieldAndManaSelf);
        private static readonly GearPiece Sigil = AbilityPiece(GearTrigger.MoveFires, GearEffect.ShieldSelf);

        private static readonly UnitDefinition Caster = Unit(new AbilityDefinition("Fireball", AbilityTargeting.CurrentTarget, AbilityEffect.Damage(DamageType.Magic, 100)));
        private static readonly UnitDefinition Rooter = Unit(new AbilityDefinition("Entangle", AbilityTargeting.CurrentTarget, AbilityEffect.Root(40)));
        private static readonly UnitDefinition Guard = Unit(null, UnitPassive.Guard);
        private static readonly UnitDefinition Flank = Unit(null, UnitPassive.Flank);
        private static readonly UnitDefinition Thorns = Unit(null, UnitPassive.Thorns, 14);

        [Test]
        public void RunestoneDoesNothingOnAMoveWithNoAmount()
        {
            Assert.That(GearUse.NoEffectReason(Runestone, Guard), Is.EqualTo(GearNoEffect.MoveHasNoAmount));
            Assert.That(GearUse.NoEffectReason(Runestone, Flank), Is.EqualTo(GearNoEffect.MoveHasNoAmount));
            Assert.That(GearUse.NoEffectReason(Runestone, Rooter), Is.EqualTo(GearNoEffect.MoveHasNoAmount));
        }

        [Test]
        public void RunestoneWorksOnACastWithDamageAndOnAPassiveWithAnAmount()
        {
            Assert.That(GearUse.NoEffectReason(Runestone, Caster), Is.EqualTo(GearNoEffect.None));
            Assert.That(GearUse.NoEffectReason(Runestone, Thorns), Is.EqualTo(GearNoEffect.None));
        }

        [Test]
        public void ManaVialBloodhornAndMirrorDoNothingOnAPassiveMove()
        {
            foreach (GearPiece piece in new[] { ManaVial, Bloodhorn, Mirror })
            {
                Assert.That(GearUse.NoEffectReason(piece, Guard), Is.EqualTo(GearNoEffect.PassiveMove), piece.Id);
                Assert.That(GearUse.NoEffectReason(piece, Thorns), Is.EqualTo(GearNoEffect.PassiveMove), piece.Id);
                Assert.That(GearUse.NoEffectReason(piece, Caster), Is.EqualTo(GearNoEffect.None), piece.Id);
            }
        }

        [Test]
        public void APieceThatAlsoShieldsStillWorksOnAPassiveMove()
        {
            Assert.That(GearUse.NoEffectReason(Lantern, Guard), Is.EqualTo(GearNoEffect.None));
        }

        [Test]
        public void StatPiecesOtherThanMovePowerAndManaWorkEverywhere()
        {
            Assert.That(GearUse.NoEffectReason(IronSword, Guard), Is.EqualTo(GearNoEffect.None));
        }

        [Test]
        public void ACombinedPieceDoesNothingOnlyWhenBothBuffsDoNothing()
        {
            GearPiece vialAndRune = Combined(GearStat.StartingMana, GearStat.MovePower);
            GearPiece vialAndSword = Combined(GearStat.StartingMana, GearStat.AttackDamage);

            Assert.That(GearUse.NoEffectReason(vialAndRune, Guard), Is.EqualTo(GearNoEffect.PassiveMove));
            Assert.That(GearUse.NoEffectReason(vialAndSword, Guard), Is.EqualTo(GearNoEffect.None));
            Assert.That(GearUse.NoEffectReason(vialAndRune, Caster), Is.EqualTo(GearNoEffect.None));
        }

        [Test]
        public void EachBuffOfACombinedPieceHasItsOwnReason()
        {
            Assert.That(GearUse.ReasonFor(GearStat.StartingMana, Guard), Is.EqualTo(GearNoEffect.PassiveMove));
            Assert.That(GearUse.ReasonFor(GearStat.AttackDamage, Guard), Is.EqualTo(GearNoEffect.None));
        }

        [TestCase(UnitPassive.Rage)]
        [TestCase(UnitPassive.UndyingRage)]
        [TestCase(UnitPassive.DeathWard)]
        [TestCase(UnitPassive.GuardianSpirit)]
        [TestCase(UnitPassive.RimBurst)]
        [TestCase(UnitPassive.GlacialWall)]
        [TestCase(UnitPassive.Flank)]
        [TestCase(UnitPassive.Spearhead)]
        public void AMoveFiresPieceOnAPassiveThatActsOnceAFightIsTaggedOnceAFight(UnitPassive passive)
        {
            Assert.That(GearUse.FiresOnceAFight(Sigil.Ability, Unit(null, passive)), Is.True);
        }

        [TestCase(UnitPassive.Permafrost)]
        [TestCase(UnitPassive.Shatter)]
        [TestCase(UnitPassive.ShadowFlank)]
        [TestCase(UnitPassive.Guard)]
        [TestCase(UnitPassive.Thorns)]
        [TestCase(UnitPassive.Backstab)]
        [TestCase(UnitPassive.Deadeye)]
        [TestCase(UnitPassive.Pickpocket)]
        public void AMoveFiresPieceOnAPassiveThatActsAgainIsNotTagged(UnitPassive passive)
        {
            Assert.That(GearUse.FiresOnceAFight(Sigil.Ability, Unit(null, passive)), Is.False);
        }

        [Test]
        public void OnlyAMoveFiresPieceOnAPassiveIsTagged()
        {
            Assert.That(GearUse.FiresOnceAFight(Sigil.Ability, Caster), Is.False, "a cast fires again");
            Assert.That(GearUse.FiresOnceAFight(Lantern.Ability, Unit(null, UnitPassive.Rage)), Is.False, "another trigger");
        }

        private static GearPiece Normal(GearStat stat)
        {
            return new GearPiece("gear." + stat, GearKind.Normal, new GearBuff(stat, 10));
        }

        private static GearPiece Combined(GearStat first, GearStat second)
        {
            return new GearPiece("combined", GearKind.Combined, new GearBuff(first, 10), new GearBuff(second, 10));
        }

        private static GearPiece AbilityPiece(GearTrigger trigger, GearEffect effect)
        {
            return new GearPiece("ability." + effect, new GearAbility(trigger, effect, 50, 20));
        }

        private static UnitDefinition Unit(AbilityDefinition ability, UnitPassive passive = UnitPassive.None, int passiveAmount = 0)
        {
            return new UnitDefinition("Unit", 500, 50, ability: ability, passive: passive, passiveAmount: passiveAmount);
        }
    }
}
