using System.Collections.Generic;
using System.Linq;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// Fills a map card with an enemy team: a tag chip on its top edge, the group's threat (a label and a line), then the
    /// units front row first, either as rows (portrait, name, class and rank) or as a strip of portrait tiles with rank badges.
    /// </summary>
    public static class EnemyTeamCard
    {
        /// <summary>The hover card's look: one row per unit.</summary>
        public static void FillRows(VisualElement card, string tag, string tagClass, EnemyTeam team, EnemyThreat threat, Color tint)
        {
            Begin(card, tag, tagClass);
            AddThreat(card, threat);
            int index = 0;
            foreach (PlacementEntry placement in Ordered(team))
            {
                card.Add(BuildRow(placement, tint, index % 2 == 1));
                index++;
            }
        }

        /// <summary>The boss card's compact look: one strip of portrait tiles.</summary>
        public static void FillTiles(VisualElement card, string tag, string tagClass, EnemyTeam team, EnemyThreat threat, Color tint)
        {
            Begin(card, tag, tagClass);
            AddThreat(card, threat);
            var strip = NewElement("team-tiles");
            foreach (PlacementEntry placement in Ordered(team))
            {
                strip.Add(BuildTile(placement, tint));
            }

            card.Add(strip);
        }

        /// <summary>Fills a card with a tag and one line of hint text (a stop that has no enemy).</summary>
        public static void FillHint(VisualElement card, string tag, string tagClass, string hint)
        {
            Begin(card, tag, tagClass);
            card.Add(NewLabel(hint, "card-hint"));
        }

        /// <summary>Adds the line of what winning the stop gives, under a rule.</summary>
        public static void AddReward(VisualElement card, string reward)
        {
            card.Add(NewLabel(reward, "card-reward"));
        }

        private static void Begin(VisualElement card, string tag, string tagClass)
        {
            card.Clear();
            Label chip = NewLabel(tag, "card-tag");
            chip.AddToClassList(tagClass);
            card.Add(chip);
        }

        private static IEnumerable<PlacementEntry> Ordered(EnemyTeam team)
        {
            return team.Placements.OrderBy(placement => placement.Cell.Row).ThenBy(placement => placement.Cell.Column);
        }

        private static void AddThreat(VisualElement card, EnemyThreat threat)
        {
            card.Add(NewLabel(ThreatText.TitleOf(threat), "threat-name"));
            card.Add(NewLabel(ThreatText.LineOf(threat), "threat-line"));
        }

        private static VisualElement BuildRow(PlacementEntry placement, Color tint, bool isOdd)
        {
            VisualElement row = NewElement("team-row");
            row.EnableInClassList("team-row--odd", isOdd);
            row.Add(BuildPortrait(placement, tint, "team-icon"));

            VisualElement text = NewElement("team-text");
            text.Add(NewLabel(GameText.Get(placement.Unit.NameKey), "team-name"));
            text.Add(NewLabel(ClassText.NameOf(placement.Unit.UnitClass), "team-class"));
            row.Add(text);

            row.Add(BuildRank(placement, "team-rank"));
            return row;
        }

        private static VisualElement BuildTile(PlacementEntry placement, Color tint)
        {
            VisualElement tile = BuildPortrait(placement, tint, "team-tile");
            tile.Add(BuildRank(placement, "team-tile-rank"));
            return tile;
        }

        private static VisualElement BuildPortrait(PlacementEntry placement, Color tint, string styleClass)
        {
            VisualElement portrait = NewElement(styleClass);
            UnitIcons.ShowShape(portrait, placement.Unit.PortraitSprite, placement.Unit.IconTint(tint));
            return portrait;
        }

        private static VisualElement BuildRank(PlacementEntry placement, string styleClass)
        {
            VisualElement rank = NewElement(styleClass);
            UnitIcons.ShowRank(rank, placement.Rank);
            return rank;
        }

        private static VisualElement NewElement(string styleClass)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.AddToClassList(styleClass);
            return element;
        }

        private static Label NewLabel(string text, string styleClass)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(styleClass);
            return label;
        }
    }
}
