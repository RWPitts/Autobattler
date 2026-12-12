using System.Collections.Generic;
using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// What the inspector describes: a unit at a rank, with its shape and colour, one line of note under the stats, an
    /// optional hint line, an owned unit's capstone lines, the XP bar of a unit the player owns, its road, and whether the player may release it from there. Owned
    /// units, Recruit dice faces, offers, enemy units and the units of a fight all come through here, so the panel does
    /// not care where a unit came from.
    /// </summary>
    public readonly struct InspectorSubject
    {
        private InspectorSubject(UnitDefinition definition, int rank, Sprite sprite, Color tint, string note, bool isEnemy, bool canRelease, string hint = null, int xp = 0, int xpToNext = 0, bool showsXp = false, bool canPromote = false, int releaseRefund = 0, Slot? gearSlot = null, PrepResult? retrainCheck = null, string capstone = null, bool isGrown = false, UnitRoad road = null)
        {
            Road = road;
            IsGrown = isGrown;
            Capstone = capstone;
            RetrainCheck = retrainCheck;
            GearSlot = gearSlot;
            ReleaseRefund = releaseRefund;
            Definition = definition;
            Rank = rank;
            Sprite = sprite;
            Tint = tint;
            Note = note;
            IsEnemy = isEnemy;
            CanRelease = canRelease;
            Hint = hint;
            Xp = xp;
            XpToNext = xpToNext;
            ShowsXp = showsXp;
            CanPromote = canPromote;
        }

        public UnitDefinition Definition { get; }

        /// <summary>The road of the unit's levels, for an owned unit or a Recruit die's face; null for any other unit.</summary>
        public UnitRoad Road { get; }

        /// <summary>Whether the unit was grown in the fight (a treant, a thornbush): it carries no class rule, whatever its definition's class.</summary>
        public bool IsGrown { get; }

        public int Rank { get; }
        public Sprite Sprite { get; }
        public Color Tint { get; }

        /// <summary>The line under the stats: how to release it, what it costs, or whose unit it is. May be empty.</summary>
        public string Note { get; }

        /// <summary>Whether the note is about an enemy (shown in a warning colour).</summary>
        public bool IsEnemy { get; }

        /// <summary>Whether the panel offers a Release button.</summary>
        public bool CanRelease { get; }

        /// <summary>The hearts releasing the unit gives back, shown on the Release button; 0 for none.</summary>
        public int ReleaseRefund { get; }

        /// <summary>Whether the panel offers a Promote button: the unit has a promotion pick open now.</summary>
        public bool CanPromote { get; }

        /// <summary>A line of advice under the note, such as that the player owns this unit and can train it, or an owned unit's branch hint tag. Null or empty for none.</summary>
        public string Hint { get; }

        /// <summary>An owned unit's capstone, its name and line, and Legend's under it, below the hint. Null or empty for none.</summary>
        public string Capstone { get; }

        /// <summary>Whether the panel shows an XP bar (only for a unit the player owns).</summary>
        public bool ShowsXp { get; }

        /// <summary>The unit's XP toward its next level.</summary>
        public int Xp { get; }

        /// <summary>The XP the next level needs; 0 at the maximum level.</summary>
        public int XpToNext { get; }

        /// <summary>Where the player's unit stands, when the card shows its gear (during prep); null for any other unit.</summary>
        public Slot? GearSlot { get; }

        /// <summary>
        /// Whether the panel offers Retrain (the Retrain boon, a promoted unit, the selected unit during prep): null for no
        /// button, Ok for a button to press, or why it can't be pressed now (the button shows greyed with the reason).
        /// </summary>
        public PrepResult? RetrainCheck { get; }

        /// <summary>
        /// One of the player's units on the bench or board (looked up in <paramref name="catalog"/>): it shows how to release
        /// it, its XP, its road, its branch's hint tag and its capstones, can be released when
        /// <paramref name="canRelease"/> (it is the selected one), and promoted when it has a pick open and
        /// <paramref name="canPromote"/> (the selected unit during prep). Releasing it gives back <paramref name="releaseRefund"/> hearts.
        /// The card shows the gear of the unit in <paramref name="gearSlot"/> when it is given, the note of
        /// <paramref name="noteKey"/> (how to release it there), and Retrain as <paramref name="retrainCheck"/> says.
        /// <paramref name="runClasses"/> are the run's classes, which Ascension offers from.
        /// </summary>
        public static InspectorSubject Owned(UnitCatalogAsset catalog, OwnedUnit unit, IReadOnlyList<UnitClass> runClasses, Color tint, bool canRelease, bool canPromote = false, int releaseRefund = 0, Slot? gearSlot = null, string noteKey = "inspector.release", PrepResult? retrainCheck = null)
        {
            UnitAsset asset = catalog.Get(unit.Entry.Id);
            string hintKey = asset.PromotionOf(unit.Branch)?.HintKey;
            string hint = string.IsNullOrEmpty(hintKey) ? null : GameText.Get(hintKey);
            return new InspectorSubject(asset.ToDefinition(unit.Form), unit.Rank, asset.PortraitSprite, asset.IconTint(tint), GameText.Get(noteKey), false, canRelease, hint, unit.Xp, unit.XpToNext, true, canPromote && unit.CanPromote, releaseRefund, gearSlot, retrainCheck, CapstoneLines(catalog.Capstones, asset.UnitClass, unit), road: UnitRoad.Of(catalog, unit, runClasses));
        }

        /// <summary>The unit's capstone, with Legend's other capstone on a line under it, or null when it has none.</summary>
        private static string CapstoneLines(CapstoneCatalogAsset capstones, UnitClass unitClass, OwnedUnit unit)
        {
            string first = CapstoneLine(capstones, unitClass, unit.Capstone);
            string legend = CapstoneLine(capstones, unitClass, unit.LegendCapstone);
            return legend == null ? first : first + "\n" + legend;
        }

        /// <summary>The capstone's name and line, or null when the unit has none (or it has no data).</summary>
        private static string CapstoneLine(CapstoneCatalogAsset capstones, UnitClass unitClass, PickOption option)
        {
            CapstoneCatalogAsset.Capstone capstone = option == PickOption.None ? null : capstones?.Get(unitClass, option);
            if (capstone == null)
            {
                return null;
            }

            string line = string.IsNullOrEmpty(capstone.LineKey) ? string.Empty : GameText.Get(capstone.LineKey);
            return GameText.Format("inspector.capstone", GameText.Get(capstone.NameKey), line);
        }

        /// <summary>A face of a Recruit die, as a recruit at the rank the die claims at: free to claim; when the player already owns the unit, it says what training with the copy would give.</summary>
        /// <param name="trainXp">The XP training with the copy gives, the die's bonus levels included (<see cref="PrepState.CopyTrainingXpAt"/>).</param>
        /// <param name="road">The road of the unit the face would give.</param>
        public static InspectorSubject DiceFace(UnitAsset asset, Color tint, bool isOwned, int rank, int trainXp, UnitRoad road)
        {
            return new InspectorSubject(asset.ToDefinition(), rank, asset.PortraitSprite, asset.IconTint(tint), GameText.Get("inspector.dice_face"), false, false, TrainHint(asset.UnitClass, isOwned, trainXp), road: road);
        }

        /// <summary>An enemy unit of the next fight, read-only.</summary>
        public static InspectorSubject Enemy(UnitAsset asset, int rank, Color tint)
        {
            return new InspectorSubject(asset.ToDefinition(), rank, asset.PortraitSprite, asset.IconTint(tint), GameText.Get("inspector.enemy"), true, false);
        }

        /// <summary>A unit of the fight on screen (either team), read-only. <paramref name="isGrown"/>: it was grown in the fight, so it has no class rule.</summary>
        public static InspectorSubject FightUnit(UnitDefinition definition, int rank, Sprite sprite, Color tint, bool isEnemy, bool isGrown)
        {
            return new InspectorSubject(definition, rank, sprite, tint, GameText.Get(isEnemy ? "inspector.enemy" : "inspector.yours"), isEnemy, false, isGrown: isGrown);
        }

        /// <summary>What training an owned class-mate with the new unit would give, or null when the player owns none.</summary>
        private static string TrainHint(UnitClass unitClass, bool isOwned, int trainXp)
        {
            return isOwned ? GameText.Format("inspector.train_hint", trainXp, ClassText.NameOf(unitClass)) : null;
        }
    }
}
