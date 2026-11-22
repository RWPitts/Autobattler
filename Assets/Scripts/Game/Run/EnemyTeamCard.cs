using System.Collections.Generic;
using System.Linq;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>Fills a side card with an enemy team: a title, then one row per unit (its shape, name, class and stars), front row first.</summary>
    public static class EnemyTeamCard
    {
        public static void Fill(VisualElement card, string title, EnemyTeam team, Color tint)
        {
            card.Clear();
            AddTitle(card, title);
            IEnumerable<PlacementEntry> ordered = team.Placements.OrderBy(placement => placement.Cell.Row).ThenBy(placement => placement.Cell.Column);
            foreach (PlacementEntry placement in ordered)
            {
                card.Add(BuildRow(placement, tint));
            }
        }

        /// <summary>Fills a card with a title and one line of hint text (a stop that has no enemy).</summary>
        public static void FillHint(VisualElement card, string title, string hint)
        {
            card.Clear();
            AddTitle(card, title);
            var label = new Label(hint) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("card-hint");
            card.Add(label);
        }

        private static void AddTitle(VisualElement card, string title)
        {
            var label = new Label(title) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("card-title");
            card.Add(label);
        }

        private static VisualElement BuildRow(PlacementEntry placement, Color tint)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList("team-row");

            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("team-icon");
            UnitIcons.ShowShape(icon, placement.Unit.BodySprite, tint);
            row.Add(icon);

            var name = new Label(GameText.Get(placement.Unit.NameKey)) { pickingMode = PickingMode.Ignore };
            name.AddToClassList("team-name");
            row.Add(name);

            var unitClass = new Label(ClassText.NameOf(placement.Unit.UnitClass)) { pickingMode = PickingMode.Ignore };
            unitClass.AddToClassList("team-class");
            row.Add(unitClass);

            var pips = new VisualElement { pickingMode = PickingMode.Ignore };
            pips.AddToClassList("team-pips");
            UnitIcons.ShowStars(pips, placement.StarLevel);
            row.Add(pips);
            return row;
        }
    }
}
