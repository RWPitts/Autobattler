using System;
using System.Collections.Generic;
using System.Globalization;
using Autobattler.Run;

namespace Autobattler
{
    /// <summary>
    /// The words of the hover box of a road node: its level and name, then what that level offers this unit. A pick already
    /// made shows what was taken. The text is in Text.csv under <c>road.*</c>; options are written like the promotion cards.
    /// </summary>
    public static class RoadText
    {
        private const string PARAGRAPH = "\n\n";

        /// <summary>The box's first line, led by the node's level: "Level 5: Promotion".</summary>
        public static string Title(LadderNode node, Func<string, string> text)
        {
            return Format(text("road.title"), node.Level, text(NameKeyOf(node.Kind)));
        }

        public static string NameKeyOf(LadderKind kind)
        {
            switch (kind)
            {
                case LadderKind.Branch: return "road.node.branch";
                case LadderKind.SecondSlot: return "road.node.second_slot";
                case LadderKind.ClassUpgrade: return "road.node.class_upgrade";
                case LadderKind.Upgrade: return "road.node.upgrade";
                case LadderKind.ThirdSlot: return "road.node.third_slot";
                case LadderKind.Capstone: return "road.node.capstone";
                case LadderKind.Ascension: return "road.node.ascension";
                case LadderKind.Legend: return "road.node.legend";
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        /// <summary>What the node of this kind offers the unit whose road this is.</summary>
        public static string Body(UnitRoad road, LadderKind kind, Func<string, string> text)
        {
            switch (kind)
            {
                case LadderKind.Branch: return Join(Branches(road, text));
                case LadderKind.SecondSlot: return text("road.second_slot");
                case LadderKind.ClassUpgrade: return ClassRuleText.UpgradeText(road.Entry.Class, road.Rank, text);
                case LadderKind.Upgrade: return Join(Upgrades(road, text));
                case LadderKind.ThirdSlot: return text("road.third_slot");
                case LadderKind.Capstone: return Join(Capstones(road, text));
                case LadderKind.Ascension: return Join(Ascensions(road, text));
                case LadderKind.Legend: return Join(Legend(road, text));
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        private static List<string> Branches(UnitRoad road, Func<string, string> text)
        {
            var parts = new List<string>();
            foreach (PickOption option in Offered(road, PromotionPick.Branch, road.Picks.Branch, road.Picks.Branch))
            {
                parts.Add(Option(PromotionCards.ForBranch(road.Asset, option, road.Rank, text), text));
            }

            return parts;
        }

        /// <summary>The upgrades of the unit's branch; before the branch is picked, both of each branch, under the branch's name.</summary>
        private static List<string> Upgrades(UnitRoad road, Func<string, string> text)
        {
            var parts = new List<string>();
            if (road.Picks.Branch != PickOption.None)
            {
                AddUpgrades(parts, road, road.Picks.Branch, road.Picks.Upgrade, text);
                return parts;
            }

            foreach (PickOption branch in Offered(road, PromotionPick.Branch, PickOption.None, PickOption.None))
            {
                string branchName = PromotionCards.ForBranch(road.Asset, branch, road.Rank, text).Name;
                parts.Add(Format(text("road.after_branch"), branchName));
                AddUpgrades(parts, road, branch, PickOption.None, text);
            }

            return parts;
        }

        private static void AddUpgrades(List<string> parts, UnitRoad road, PickOption branch, PickOption taken, Func<string, string> text)
        {
            foreach (PickOption option in Offered(road, PromotionPick.Upgrade, taken, branch))
            {
                parts.Add(Option(PromotionCards.ForUpgrade(road.Asset, branch, option, road.Rank, text), text));
            }
        }

        private static List<string> Capstones(UnitRoad road, Func<string, string> text)
        {
            var parts = new List<string>();
            foreach (PickOption option in Offered(road, PromotionPick.Capstone, road.Picks.Capstone, road.Picks.Branch))
            {
                parts.Add(Capstone(road, option, text));
            }

            return parts;
        }

        /// <summary>The capstone Legend adds: the one not picked at the capstone level, or both while that pick is still to make.</summary>
        private static List<string> Legend(UnitRoad road, Func<string, string> text)
        {
            var parts = new List<string> { text("road.legend") };
            foreach (PickOption option in Offered(road, PromotionPick.Capstone, PickOption.None, road.Picks.Branch))
            {
                if (option != road.Picks.Capstone)
                {
                    parts.Add(Capstone(road, option, text));
                }
            }

            return parts;
        }

        private static List<string> Ascensions(UnitRoad road, Func<string, string> text)
        {
            var parts = new List<string>();
            UnitClass? taken = road.Picks.Ascended;
            if (!taken.HasValue)
            {
                parts.Add(text("road.ascension"));
            }

            foreach (UnitClass unitClass in taken.HasValue ? new[] { taken.Value } : road.AscensionChoices)
            {
                parts.Add(Option(PromotionCards.ForRule(unitClass, text), text));
            }

            return parts;
        }

        /// <summary>The options of a pick that a box lists: the one taken, else every one with data.</summary>
        private static IEnumerable<PickOption> Offered(UnitRoad road, PromotionPick pick, PickOption taken, PickOption branch)
        {
            if (taken != PickOption.None)
            {
                yield return taken;
                yield break;
            }

            foreach (PickOption option in new[] { PickOption.First, PickOption.Second })
            {
                if (road.Entry.Options.Has(pick, branch, option))
                {
                    yield return option;
                }
            }
        }

        private static string Capstone(UnitRoad road, PickOption option, Func<string, string> text)
        {
            CapstoneCatalogAsset.Capstone capstone = road.Capstones.Get(road.Asset.UnitClass, option);
            return Option(PromotionCards.ForCapstone(capstone, option, text), text);
        }

        private static string Option(PromotionCard card, Func<string, string> text)
        {
            return Format(text("road.option"), card.Name, card.Line);
        }

        private static string Join(IEnumerable<string> parts)
        {
            return string.Join(PARAGRAPH, parts);
        }

        private static string Format(string pattern, params object[] args)
        {
            return string.Format(CultureInfo.InvariantCulture, pattern, args);
        }
    }
}
