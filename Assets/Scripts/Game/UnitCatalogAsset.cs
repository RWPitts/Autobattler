using System.Collections.Generic;
using System.Linq;
using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// The units the shop can sell, as assets, in a fixed order. It builds the prep rules' <see cref="UnitCatalog"/> and
    /// looks a unit up by its catalog id, which is the unit's name text key.
    /// </summary>
    [CreateAssetMenu(fileName = "UnitCatalog", menuName = "Autobattler/Unit Catalog")]
    public sealed class UnitCatalogAsset : ScriptableObject
    {
        /// <summary>Every form a unit's move can take: the base move, both branches and each of their upgrades.</summary>
        private static readonly MoveForm[] MOVE_FORMS =
        {
            MoveForm.Base,
            new MoveForm(PickOption.First), new MoveForm(PickOption.First, PickOption.First), new MoveForm(PickOption.First, PickOption.Second),
            new MoveForm(PickOption.Second), new MoveForm(PickOption.Second, PickOption.First), new MoveForm(PickOption.Second, PickOption.Second),
        };

        [SerializeField, Tooltip("Every unit the shop can sell, in a fixed order. The order is part of the shop's rules: the same run seed gives the same shops only while it stays the same.")]
        private List<UnitAsset> units = new List<UnitAsset>();

        [SerializeField, Tooltip("Enemy-only units of the class Monster. Fights find them by id (DefinitionOf), but the shop never sells them: they are not part of BuildCatalog or Get.")]
        private List<UnitAsset> monsters = new List<UnitAsset>();

        [SerializeField, Tooltip("The 2 capstones of each class, offered at the level-20 promotion pick. Empty: no unit has a capstone pick.")]
        private CapstoneCatalogAsset capstones;

        public IReadOnlyList<UnitAsset> Units => units;
        public IReadOnlyList<UnitAsset> Monsters => monsters;

        /// <summary>The capstones of each class; null when the catalog has none.</summary>
        public CapstoneCatalogAsset Capstones => capstones;

        /// <summary>The catalog the prep rules sell from: one entry per unit, in this asset's order.</summary>
        public UnitCatalog BuildCatalog()
        {
            var entries = new List<CatalogEntry>(units.Count);
            foreach (UnitAsset unit in units)
            {
                if (unit == null)
                {
                    throw new System.InvalidOperationException("The unit catalog " + name + " has an empty slot.");
                }

                entries.Add(new CatalogEntry(unit.NameKey, unit.FirstAct, unit.UnitClass, OptionsOf(unit)));
            }

            return new UnitCatalog(entries);
        }

        /// <summary>
        /// Which promotion options of a unit exist (its branches' second upgrades, its class's capstones and the other classes'
        /// rules that work on it), and what its capstones do in the fight.
        /// </summary>
        private PromotionOptions OptionsOf(UnitAsset unit)
        {
            CapstoneCatalogAsset.Capstone first = capstones != null ? capstones.Get(unit.UnitClass, PickOption.First) : null;
            CapstoneCatalogAsset.Capstone second = capstones != null ? capstones.Get(unit.UnitClass, PickOption.Second) : null;
            return new PromotionOptions(
                unit.FirstPromotion != null && unit.FirstPromotion.HasSecondUpgrade,
                unit.SecondPromotion != null && unit.SecondPromotion.HasSecondUpgrade,
                first != null,
                second != null,
                first?.Rule ?? default,
                second?.Rule ?? default,
                AscensionsOf(unit));
        }

        /// <summary>
        /// The other classes whose rule works on the unit in every form of its move, so no branch, upgrade or Retrain leaves an
        /// ascended rule doing nothing.
        /// </summary>
        private static List<UnitClass> AscensionsOf(UnitAsset unit)
        {
            UnitDefinition[] forms = MOVE_FORMS.Select(form => unit.ToDefinition(form)).ToArray();
            var ascensions = new List<UnitClass>();
            for (int classId = 0; classId < RunRules.CLASS_COUNT; classId++)
            {
                if (classId != (int)unit.UnitClass && forms.All(form => ClassRuleFit.Works(form, classId)))
                {
                    ascensions.Add((UnitClass)classId);
                }
            }

            return ascensions;
        }

        /// <summary>The unit with this catalog id.</summary>
        /// <exception cref="KeyNotFoundException">No unit in the catalog has this id.</exception>
        public UnitAsset Get(string id)
        {
            return FindIn(units, id) ?? throw new KeyNotFoundException("The unit catalog " + name + " has no unit with the id " + id + ".");
        }

        /// <summary>
        /// The simulation stats of the unit with this id, looked up in the shop units, then the monsters. This is what
        /// <c>PrepState.BuildTeam</c> and the enemy groups ask for.
        /// </summary>
        /// <exception cref="KeyNotFoundException">Neither list has a unit with this id.</exception>
        public UnitDefinition DefinitionOf(string id)
        {
            return DefinitionOf(id, MoveForm.Base);
        }

        /// <summary>The simulation stats of the unit with this id, with the move of a promotion form (a player's unit). Enemies use the base move.</summary>
        /// <exception cref="KeyNotFoundException">Neither list has a unit with this id.</exception>
        public UnitDefinition DefinitionOf(string id, MoveForm form)
        {
            UnitAsset unit = FindIn(units, id) ?? FindIn(monsters, id)
                ?? throw new KeyNotFoundException("The unit catalog " + name + " has no unit or monster with the id " + id + ".");
            return unit.ToDefinition(form);
        }

        private static UnitAsset FindIn(List<UnitAsset> list, string id)
        {
            foreach (UnitAsset unit in list)
            {
                if (unit != null && unit.NameKey == id)
                {
                    return unit;
                }
            }

            return null;
        }
    }
}
