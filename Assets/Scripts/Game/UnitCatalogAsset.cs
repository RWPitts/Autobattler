using System.Collections.Generic;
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
        [SerializeField, Tooltip("Every unit the shop can sell, in a fixed order. The order is part of the shop's rules: the same run seed gives the same shops only while it stays the same.")]
        private List<UnitAsset> units = new List<UnitAsset>();

        [SerializeField, Tooltip("Enemy-only units of the class Monster. Fights find them by id (DefinitionOf), but the shop never sells them: they are not part of BuildCatalog or Get.")]
        private List<UnitAsset> monsters = new List<UnitAsset>();

        public IReadOnlyList<UnitAsset> Units => units;
        public IReadOnlyList<UnitAsset> Monsters => monsters;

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

                entries.Add(new CatalogEntry(unit.NameKey, unit.Tier, unit.UnitClass));
            }

            return new UnitCatalog(entries);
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
