using System;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The run's leader portrait and its boon icons in a top bar (the map's and the prep screen's): one slot for the leader
    /// and one per boon pick, empty slots shown faint, and a hover box with the name and line of the icon under the pointer.
    /// It is only a picture of the run's bonuses.
    /// </summary>
    public sealed class RunPicksBar
    {
        private const string SLOT_CLASS = "pick-icon";
        private const string LEADER_SLOT_CLASS = "pick-icon--leader";
        private const string EMPTY_CLASS = "pick-icon--empty";
        private const float HOVER_GAP = 8f;

        private readonly VisualElement bar;
        private readonly VisualElement hover;
        private readonly Label hoverName;
        private readonly Label hoverLine;
        private readonly VisualElement leaderSlot;
        private readonly VisualElement[] boonSlots = new VisualElement[RunRules.BOON_PICKS];
        private readonly string[] artClasses = new string[RunRules.BOON_PICKS + 1];
        private readonly Func<string>[] names = new Func<string>[RunRules.BOON_PICKS + 1];
        private readonly Func<string>[] lines = new Func<string>[RunRules.BOON_PICKS + 1];

        /// <param name="bar">The row in the top bar the slots are built in.</param>
        /// <param name="hover">The hover box (absolute, in the same document) with the labels picks-hover-name and picks-hover-line.</param>
        public RunPicksBar(VisualElement bar, VisualElement hover)
        {
            this.bar = bar;
            this.hover = hover;
            hoverName = hover.Q<Label>("picks-hover-name");
            hoverLine = hover.Q<Label>("picks-hover-line");
            hover.pickingMode = PickingMode.Ignore;
            leaderSlot = Slot(0);
            leaderSlot.AddToClassList(LEADER_SLOT_CLASS);
            for (int i = 0; i < boonSlots.Length; i++)
            {
                boonSlots[i] = Slot(i + 1);
            }

            HideHover();
        }

        /// <summary>The leader's slot, where a picked leader flies to.</summary>
        public VisualElement LeaderSlot => leaderSlot;

        /// <summary>The slot of the boon taken in pick <paramref name="pick"/> (0-based), where it flies to.</summary>
        public VisualElement BoonSlot(int pick)
        {
            return boonSlots[Mathf.Clamp(pick, 0, boonSlots.Length - 1)];
        }

        public void SetVisible(bool isVisible)
        {
            bar.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
            if (!isVisible)
            {
                HideHover();
            }
        }

        /// <summary>Shows the leader and the boons of a run's bonuses (none: every slot empty).</summary>
        public void Refresh(RunBonuses bonuses)
        {
            LeaderKind? leader = bonuses?.Leader;
            if (leader.HasValue)
            {
                LeaderKind kind = leader.Value;
                Fill(0, RunPickText.ArtClassOf(kind), () => RunPickText.NameOf(kind), () => RunPickText.LineOf(kind));
            }
            else
            {
                Fill(0, null, null, null);
            }

            for (int i = 0; i < boonSlots.Length; i++)
            {
                if (bonuses != null && i < bonuses.Boons.Count)
                {
                    BoonKind kind = bonuses.Boons[i];
                    Fill(i + 1, RunPickText.ArtClassOf(kind), () => RunPickText.NameOf(kind), () => RunPickText.LineOf(kind));
                }
                else
                {
                    Fill(i + 1, null, null, null);
                }
            }
        }

        private VisualElement Slot(int index)
        {
            var slot = new VisualElement();
            slot.AddToClassList(SLOT_CLASS);
            slot.RegisterCallback<PointerEnterEvent>(_ => ShowHover(index, slot));
            slot.RegisterCallback<PointerLeaveEvent>(_ => HideHover());
            bar.Add(slot);
            return slot;
        }

        private VisualElement SlotAt(int index)
        {
            return index == 0 ? leaderSlot : boonSlots[index - 1];
        }

        private void Fill(int index, string artClass, Func<string> name, Func<string> line)
        {
            VisualElement slot = SlotAt(index);
            if (artClasses[index] != null)
            {
                slot.RemoveFromClassList(artClasses[index]);
            }

            artClasses[index] = artClass;
            names[index] = name;
            lines[index] = line;
            if (artClass != null)
            {
                slot.AddToClassList(artClass);
            }

            slot.EnableInClassList(EMPTY_CLASS, artClass == null);
        }

        private void ShowHover(int index, VisualElement slot)
        {
            if (names[index] == null)
            {
                return;
            }

            hoverName.text = names[index]();
            hoverLine.text = lines[index]();
            Rect area = slot.worldBound;
            Vector2 topLeft = hover.parent.WorldToLocal(new Vector2(area.xMin, area.yMax + HOVER_GAP));
            hover.style.left = topLeft.x;
            hover.style.top = topLeft.y;
            hover.style.display = DisplayStyle.Flex;
        }

        private void HideHover()
        {
            hover.style.display = DisplayStyle.None;
        }
    }
}
