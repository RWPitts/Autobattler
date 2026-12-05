using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The prep row beside the Recruit dice: Buy XP, and the cover that shows while a unit is dragged over the row
    /// ("Release": dropping it there releases the unit) or a piece of gear is ("Sell": dropping it there sells it).
    /// </summary>
    public sealed class ShopView
    {
        private const string UNAFFORDABLE_CLASS = "unaffordable";
        private const string RELEASE_CLASS = "shop-row--release";
        private const string SELL_CLASS = "shop-row--sell";

        private readonly BattleFlow loop;
        private readonly ShopFeedbackSettings settings;
        private readonly VisualElement row;
        private readonly Label releaseLabel;
        private readonly Button xpButton;

        public ShopView(VisualElement root, BattleFlow loop, PrepCommands commands, ShopFeedbackSettings settings)
        {
            this.loop = loop;
            this.settings = settings;
            row = root.Q("shop-row");
            releaseLabel = root.Q<Label>("release-label");

            xpButton = root.Q<Button>("xp-button");
            xpButton.Q<Label>("xp-title").text = GameText.Get("shop.xp");
            xpButton.clicked += () => commands.BuyXp();
        }

        public VisualElement XpButton => xpButton;

        /// <summary>Whether a panel point is over the prep row, where a dropped unit is released and a dropped piece of gear is sold.</summary>
        public bool Contains(Vector2 panelPoint)
        {
            return row.worldBound.Contains(panelPoint);
        }

        /// <summary>Shows or hides the "Release" cover over the row while a unit is dragged over it; it names the hearts the release gives back.</summary>
        public void ShowReleasePreview(bool show, int refund = 0)
        {
            row.EnableInClassList(RELEASE_CLASS, show);
            if (show)
            {
                releaseLabel.text = ReleaseText.Of(refund);
            }
        }

        /// <summary>Shows or hides the "Sell" cover over the row while a piece of gear is dragged over it; it names the gold selling gives.</summary>
        public void ShowSellPreview(bool show, int gold = 0)
        {
            row.EnableInClassList(RELEASE_CLASS, show);
            row.EnableInClassList(SELL_CLASS, show);
            if (show)
            {
                releaseLabel.text = GameText.Format("gear.sell", gold);
            }
        }

        public void Refresh()
        {
            PrepState state = loop.State;
            int xpCost = state.Bonuses.XpCost;
            xpButton.Q<Label>("xp-price").text = GameText.Format("price.format", xpCost);
            xpButton.EnableInClassList(UNAFFORDABLE_CLASS, state.Gold < xpCost || state.Party.IsMax);
        }

        /// <summary>Swells one of the row's buttons once.</summary>
        public void PopButton(VisualElement button)
        {
            PanelMotion.Pulse(button, settings.ButtonPopSeconds, settings.ButtonPopScale);
        }
    }
}
