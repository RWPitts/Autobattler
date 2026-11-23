using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The map's two enemy cards: the boss's team, always visible, and the card for the stop the pointer is on (a fight
    /// or elite shows its enemy team with the ranks it has on that stop's floor; any other stop shows a line about what it is).
    /// </summary>
    public sealed class EnemyPreview
    {
        private readonly VisualElement bossCard;
        private readonly VisualElement hoverCard;
        private readonly EnemyGroupCatalogAsset groups;
        private readonly Color tint;

        public EnemyPreview(VisualElement bossCard, VisualElement hoverCard, EnemyGroupCatalogAsset groups, Color tint)
        {
            this.bossCard = bossCard;
            this.hoverCard = hoverCard;
            this.groups = groups;
            this.tint = tint;
        }

        /// <summary>Fills the boss card with the boss's team.</summary>
        public void ShowBoss(ActMap map)
        {
            ShowGroup(bossCard, GameText.Get("preview.title_boss"), groups.Get(map.Boss.GroupId), RunRules.BOSS_FLOOR);
        }

        /// <summary>Shows the card of a stop: its enemy team, or a hint about it.</summary>
        public void ShowStop(MapStop stop)
        {
            if (stop.HasEnemy)
            {
                string titleKey = stop.Type == StopType.Elite ? "preview.title_elite" : stop.Type == StopType.Boss ? "preview.title_boss" : "preview.title_fight";
                ShowGroup(hoverCard, GameText.Get(titleKey), groups.Get(stop.GroupId), stop.Id.Floor);
            }
            else
            {
                EnemyTeamCard.FillHint(hoverCard, StopKinds.NameOf(stop.Type), GameText.Get(StopKinds.HintKeyOf(stop.Type)));
            }

            hoverCard.style.display = DisplayStyle.Flex;
        }

        private void ShowGroup(VisualElement card, string title, EnemyGroupAsset group, int floor)
        {
            EnemyTeamCard.Fill(card, title, group.TeamOnFloor(floor), group.Threat, tint);
        }

        public void Hide()
        {
            hoverCard.style.display = DisplayStyle.None;
        }
    }
}
