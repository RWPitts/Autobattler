using Autobattler.Run;
using UnityEngine;

namespace Autobattler
{
    /// <summary>What an Act run draws from, as assets: the units, the enemy groups and the events. <see cref="BuildContent"/> makes the run rules' plain <see cref="RunContent"/>.</summary>
    [CreateAssetMenu(fileName = "RunContent", menuName = "Autobattler/Run/Run Content")]
    public sealed class RunContentAsset : ScriptableObject
    {
        [SerializeField, Tooltip("The units the shop, the rewards and the merchant sell, and where their sprites and stats come from.")]
        private UnitCatalogAsset units;

        [SerializeField, Tooltip("Every enemy group of the Act: normal fights by stage, elites and the boss.")]
        private EnemyGroupCatalogAsset groups;

        [SerializeField, Tooltip("Every event the map can draw.")]
        private EventCatalogAsset events;

        [SerializeField, Tooltip("The scenery behind the board in a normal fight. Empty leaves the camera's plain colour.")]
        private GameObject fightBackdrop;

        [SerializeField, Tooltip("The scenery behind the board in an elite or boss fight. Empty leaves the camera's plain colour.")]
        private GameObject bigFightBackdrop;

        public UnitCatalogAsset Units => units;
        public EnemyGroupCatalogAsset Groups => groups;
        public EventCatalogAsset Events => events;
        public GameObject FightBackdrop => fightBackdrop;
        public GameObject BigFightBackdrop => bigFightBackdrop;

        public RunContent BuildContent()
        {
            return new RunContent(units.BuildCatalog(), groups.BuildCatalog(), events.BuildCatalog());
        }
    }
}
