using System;
using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// The 2 capstones of each class, which a unit picks one of at its level-20 promotion pick. A capstone with no name
    /// key has no data yet and is never offered. Capstones change nothing in the fight yet (step 5j.3 adds their effects).
    /// </summary>
    [CreateAssetMenu(fileName = "CapstoneCatalog", menuName = "Autobattler/Capstone Catalog")]
    public sealed class CapstoneCatalogAsset : ScriptableObject
    {
        [SerializeField, Tooltip("The capstones of each class, one entry per class. A class with no entry has no capstones.")]
        private List<ClassCapstones> classes = new List<ClassCapstones>();

        /// <summary>A capstone of a class, or null when it has no data.</summary>
        public Capstone Get(UnitClass unitClass, PickOption option)
        {
            foreach (ClassCapstones entry in classes)
            {
                if (entry.UnitClass == unitClass)
                {
                    Capstone capstone = entry.Of(option);
                    return capstone != null && capstone.HasData ? capstone : null;
                }
            }

            return null;
        }

        /// <summary>Whether a capstone of a class has data.</summary>
        public bool Has(UnitClass unitClass, PickOption option)
        {
            return Get(unitClass, option) != null;
        }

        /// <summary>The 2 capstones of one class.</summary>
        [Serializable]
        public sealed class ClassCapstones
        {
            [SerializeField, Tooltip("The class these capstones belong to.")]
            private UnitClass unitClass;

            [SerializeField, Tooltip("The class's first capstone.")]
            private Capstone first = new Capstone();

            [SerializeField, Tooltip("The class's second capstone.")]
            private Capstone second = new Capstone();

            public ClassCapstones(UnitClass unitClass)
            {
                this.unitClass = unitClass;
            }

            public UnitClass UnitClass => unitClass;

            public Capstone Of(PickOption option)
            {
                return option == PickOption.First ? first : option == PickOption.Second ? second : null;
            }
        }

        /// <summary>One capstone: the text keys of its name and of the line that says what it does.</summary>
        [Serializable]
        public sealed class Capstone
        {
            [SerializeField, Tooltip("Text key of the capstone's name in Text.csv. Empty: the capstone has no data yet and is not offered.")]
            private string nameKey;

            [SerializeField, Tooltip("Text key of the line in Text.csv that says what the capstone does.")]
            private string lineKey;

            public string NameKey => nameKey;
            public string LineKey => lineKey;
            public bool HasData => !string.IsNullOrEmpty(nameKey);
        }
    }
}
