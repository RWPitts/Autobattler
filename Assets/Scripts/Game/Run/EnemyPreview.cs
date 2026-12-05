using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The map's two enemy cards: the boss's team, always visible in the corner, and the card beside the stop the pointer is
    /// on, with a pointer to it (a fight or elite shows its enemy team with the ranks it has on that stop's floor, an elite
    /// adds its reward; any other stop shows a line about what it is).
    /// </summary>
    public sealed class EnemyPreview
    {
        private const string LEFT_CLASS = "preview-card--left";
        private const string ARROW_CLASS = "preview-arrow";

        private readonly VisualElement bossCard;
        private readonly VisualElement hoverCard;
        private readonly VisualElement area;
        private readonly EnemyGroupCatalogAsset groups;
        private readonly Color tint;
        private readonly PreviewPlacement placement;
        private readonly VisualElement arrow;
        private Rect anchor;

        /// <param name="area">The part of the screen the hover card stays in (the map, beside the party's views).</param>
        public EnemyPreview(VisualElement bossCard, VisualElement hoverCard, VisualElement area, EnemyGroupCatalogAsset groups, Color tint, PreviewPlacement placement)
        {
            this.bossCard = bossCard;
            this.hoverCard = hoverCard;
            this.area = area;
            this.groups = groups;
            this.tint = tint;
            this.placement = placement;
            arrow = new VisualElement { pickingMode = PickingMode.Ignore };
            arrow.AddToClassList(ARROW_CLASS);
            hoverCard.RegisterCallback<GeometryChangedEvent>(_ => Place());
        }

        /// <summary>Fills the boss card with the boss's team.</summary>
        public void ShowBoss(ActMap map)
        {
            EnemyGroupAsset group = groups.Get(map.Boss.GroupId);
            EnemyTeamCard.FillTiles(bossCard, GameText.Get("preview.title_boss"), StopKinds.TagClassOf(StopType.Boss), group.TeamOnFloor(RunRules.BOSS_FLOOR), group.Threat, tint);
        }

        /// <summary>Shows the card of a stop beside it: its enemy team, or a hint about it.</summary>
        /// <param name="stopBounds">The stop's box in world space (its element's world bound).</param>
        public void ShowStop(MapStop stop, Rect stopBounds)
        {
            string tagClass = StopKinds.TagClassOf(stop.Type);
            if (stop.HasEnemy)
            {
                EnemyGroupAsset group = groups.Get(stop.GroupId);
                EnemyTeamCard.FillRows(hoverCard, GameText.Get(TitleKeyOf(stop.Type)), tagClass, group.TeamOnFloor(stop.Id.Floor), group.Threat, tint);
                if (stop.Type == StopType.Elite)
                {
                    EnemyTeamCard.AddReward(hoverCard, GameText.Get("preview.reward_elite"));
                }
            }
            else
            {
                EnemyTeamCard.FillHint(hoverCard, StopKinds.NameOf(stop.Type), tagClass, GameText.Get(StopKinds.HintKeyOf(stop.Type)));
            }

            hoverCard.Add(arrow);
            anchor = hoverCard.parent.WorldToLocal(stopBounds);
            hoverCard.style.display = DisplayStyle.Flex;
            Place();
        }

        public void Hide()
        {
            hoverCard.style.display = DisplayStyle.None;
        }

        private static string TitleKeyOf(StopType type)
        {
            return type == StopType.Elite ? "preview.title_elite" : type == StopType.Boss ? "preview.title_boss" : "preview.title_fight";
        }

        /// <summary>Puts the hover card beside its stop and points its arrow at it; runs again whenever the card's size changes.</summary>
        private void Place()
        {
            VisualElement screen = hoverCard.parent;
            var cardSize = new Vector2(SizeOrZero(hoverCard.resolvedStyle.width), SizeOrZero(hoverCard.resolvedStyle.height));
            Rect bounds = screen.WorldToLocal(area.worldBound);
            var screenSize = new Vector2(Mathf.Min(bounds.xMax, screen.resolvedStyle.width), Mathf.Min(bounds.yMax, screen.resolvedStyle.height));
            PreviewPlace place = placement.Place(anchor, cardSize, screenSize);
            hoverCard.style.left = place.Position.x;
            hoverCard.style.top = place.Position.y;
            hoverCard.EnableInClassList(LEFT_CLASS, place.IsLeft);
            arrow.style.top = place.ArrowY - SizeOrZero(hoverCard.resolvedStyle.borderTopWidth);
        }

        private static float SizeOrZero(float size)
        {
            return float.IsNaN(size) ? 0f : size;
        }
    }
}
