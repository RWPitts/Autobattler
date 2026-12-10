using System.Collections.Generic;
using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>What an Act run draws from, as assets: the units, the enemy groups, the events and the gear. <see cref="BuildContent"/> makes the run rules' plain <see cref="RunContent"/>.</summary>
    [CreateAssetMenu(fileName = "RunContent", menuName = "Autobattler/Run/Run Content")]
    public sealed class RunContentAsset : ScriptableObject
    {
        [SerializeField, Tooltip("The units the shop, the rewards and the merchant sell, and where their sprites and stats come from.")]
        private UnitCatalogAsset units;

        [SerializeField, Tooltip("Every enemy group of the Act: normal fights by stage, elites and the boss.")]
        private EnemyGroupCatalogAsset groups;

        [SerializeField, Tooltip("Every event the map can draw.")]
        private EventCatalogAsset events;

        [SerializeField, Tooltip("Every piece of gear the run can hand out: each stat piece in its normal and Masterwork versions, and each ability piece.")]
        private GearCatalogAsset gear;

        [SerializeField, Tooltip("The scenery behind the board in a normal fight. Empty leaves the camera's plain colour.")]
        private GameObject fightBackdrop;

        [SerializeField, Tooltip("The scenery behind the board in an elite fight, also used by a boss with no dedicated scenery.")]
        private GameObject bigFightBackdrop;

        [SerializeField, Tooltip("The boss arena. Empty uses the elite backdrop.")]
        private GameObject bossBackdrop;

        public UnitCatalogAsset Units => units;
        public EnemyGroupCatalogAsset Groups => groups;
        public EventCatalogAsset Events => events;
        public GearCatalogAsset Gear => gear;
        public GameObject FightBackdrop => fightBackdrop;
        public GameObject BigFightBackdrop => bigFightBackdrop;
        public GameObject BossBackdrop => bossBackdrop;

        public RunContent BuildContent()
        {
            return new RunContent(units.BuildCatalog(), groups.BuildCatalog(), events.BuildCatalog(), BuildGear());
        }

        /// <summary>The gear catalog alone, for screens that show gear before a run exists (the map's party views).</summary>
        public GearCatalog BuildGear()
        {
            var pieces = new List<GearPiece>();
            foreach (GearCatalogAsset.Entry entry in gear.Entries)
            {
                pieces.Add(gear.ToPiece(entry.NameKey, false));
                pieces.Add(gear.ToPiece(entry.NameKey, true));
            }

            foreach (GearCatalogAsset.AbilityEntry ability in gear.AbilityPieces)
            {
                pieces.Add(gear.ToPiece(ability.NameKey, false));
            }

            return new GearCatalog(pieces);
        }
    }
}
