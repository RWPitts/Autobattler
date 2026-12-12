using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The road on the unit card (UnitCard.uxml's inspector-road): one node per milestone of the unit's levels, shaped by
    /// kind (a star for a pick, a square for a gear slot, a diamond for a class rule), lit once reached, dimmed while
    /// locked, and pulsing while its pick is open. Hovering a node shows what that level offers in a box beside the card.
    /// </summary>
    public sealed class UnitRoadView
    {
        /// <summary>A node's class: the card leaves these hoverable inside its scrolling part.</summary>
        public const string NODE_CLASS = "road-node";

        private const string SHAPE_CLASS = "road-node__shape";
        private const string LEVEL_CLASS = "road-node__level";
        private const string LOCKED_CLASS = "road-node--locked";
        private const string OPEN_CLASS = "road-node--open";
        private const string PULSE_CLASS = "road-node--pulse";
        private const float BOX_GAP = 10f;
        private const float SCREEN_MARGIN = 8f;

        private readonly VisualElement card;
        private readonly VisualElement row;
        private readonly VisualElement box;
        private readonly HoverBox hover;
        private readonly List<Node> nodes = new List<Node>();
        private UnitRoad road;
        private int hovered = -1;
        private bool pulsing;

        /// <param name="documentRoot">The root of a document holding the unit card and a picks-hover box.</param>
        /// <param name="pulseSeconds">Real seconds between the two sizes of an open pick's node.</param>
        public UnitRoadView(VisualElement documentRoot, float pulseSeconds)
        {
            card = documentRoot.Q("inspector");
            row = card.Q("inspector-road");
            box = documentRoot.Q("picks-hover");
            hover = new HoverBox(box);
            box.RegisterCallback<GeometryChangedEvent>(_ => KeepBoxOnScreen());
            row.schedule.Execute(TogglePulse).Every((long)(pulseSeconds * 1000f));
        }

        /// <summary>Draws a unit's road, or none. The hover box closes when the card turns to another unit.</summary>
        public void Show(UnitRoad shown, bool isNewUnit)
        {
            road = shown;
            if (road == null || isNewUnit)
            {
                Hide();
            }

            row.style.display = road == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (road == null)
            {
                return;
            }

            for (int i = 0; i < road.Nodes.Count; i++)
            {
                if (i == nodes.Count)
                {
                    nodes.Add(CreateNode(i));
                }

                nodes[i].Show(road.Nodes[i]);
            }

            if (hovered >= 0)
            {
                ShowBox();
            }
        }

        /// <summary>Nodes take the pointer only on a card in its own place; a card beside a row lets it through.</summary>
        public void SetPicking(PickingMode picking)
        {
            foreach (Node node in nodes)
            {
                node.Element.pickingMode = picking;
            }

            if (picking == PickingMode.Ignore)
            {
                Hide();
            }
        }

        /// <summary>Closes the hover box, if the road opened it (other parts of the screen use the same box).</summary>
        public void Hide()
        {
            if (hovered >= 0)
            {
                hovered = -1;
                hover.Hide();
            }
        }

        private Node CreateNode(int index)
        {
            var node = new Node();
            row.Add(node.Element);
            node.Element.RegisterCallback<PointerEnterEvent>(_ =>
            {
                hovered = index;
                ShowBox();
            });
            node.Element.RegisterCallback<PointerLeaveEvent>(_ =>
            {
                if (hovered == index)
                {
                    Hide();
                }
            });
            return node;
        }

        private void ShowBox()
        {
            LadderNode node = road.Nodes[hovered];
            hover.ShowLeftOf(RoadText.Title(node, GameText.Get), RoadText.Body(road, node.Kind, GameText.Get), card.worldBound, row.worldBound.yMin, BOX_GAP);
        }

        private void KeepBoxOnScreen()
        {
            if (hovered < 0)
            {
                return;
            }

            float lowest = box.parent.layout.height - SCREEN_MARGIN - box.layout.height;
            if (box.layout.y > lowest)
            {
                box.style.top = Mathf.Max(SCREEN_MARGIN, lowest);
            }
        }

        private void TogglePulse()
        {
            pulsing = !pulsing;
            foreach (Node node in nodes)
            {
                node.Element.EnableInClassList(PULSE_CLASS, pulsing);
            }
        }

        /// <summary>One milestone: its shape over its level.</summary>
        private sealed class Node
        {
            private readonly Label level = new Label { pickingMode = PickingMode.Ignore };

            public Node()
            {
                Element = new VisualElement();
                Element.AddToClassList(NODE_CLASS);
                var shape = new VisualElement { pickingMode = PickingMode.Ignore };
                shape.AddToClassList(SHAPE_CLASS);
                level.AddToClassList(LEVEL_CLASS);
                Element.Add(shape);
                Element.Add(level);
            }

            public VisualElement Element { get; }

            public void Show(LadderNode node)
            {
                level.text = node.Level.ToString();
                Element.EnableInClassList(LOCKED_CLASS, node.State == LadderState.Locked);
                Element.EnableInClassList(OPEN_CLASS, node.State == LadderState.PickOpen);
                Element.EnableInClassList("road-node--pick", ShapeOf(node.Kind) == Shape.Pick);
                Element.EnableInClassList("road-node--slot", ShapeOf(node.Kind) == Shape.Slot);
                Element.EnableInClassList("road-node--rule", ShapeOf(node.Kind) == Shape.Rule);
            }

            private static Shape ShapeOf(LadderKind kind)
            {
                switch (kind)
                {
                    case LadderKind.SecondSlot:
                    case LadderKind.ThirdSlot:
                        return Shape.Slot;
                    case LadderKind.ClassUpgrade:
                    case LadderKind.Legend:
                        return Shape.Rule;
                    default:
                        return Shape.Pick;
                }
            }

            private enum Shape
            {
                Pick,
                Slot,
                Rule,
            }
        }
    }
}
