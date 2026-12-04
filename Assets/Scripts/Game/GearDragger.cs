using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// Mouse control of gear during prep. Any element carrying a <see cref="GearLocation"/> as its user data (an Armory
    /// chip, a filled slot on the unit card) can be dragged: dropping it on a unit on the board or bench puts it on that
    /// unit, on the Armory strip takes it off, and on the prep row sells it (a worn piece is taken off and sold in one
    /// drop). Over a unit the target is marked green or red, with a warning when the piece would do nothing on it. A drop
    /// that is refused or lands on nothing snaps the picture back to where it came from.
    /// </summary>
    public sealed class GearDragger
    {
        private const float DRAG_START_DISTANCE = 10f;
        private const float WARNING_GAP = 8f;

        private readonly VisualElement documentRoot;
        private readonly BattleFlow loop;
        private readonly UnitSelection selection;
        private readonly PrepCommands commands;
        private readonly BoardPicker board;
        private readonly BenchView bench;
        private readonly ShopView shop;
        private readonly ArmoryStrip armory;
        private readonly GearPictures pictures;
        private readonly GearTooltip tooltip;
        private readonly DropCursor cursor;
        private readonly VisualElement ghost;
        private readonly Label warning;
        private readonly GearFeedbackSettings feedbackSettings;

        private bool isPressed;
        private bool isDragging;
        private int pointerId;
        private GearLocation source;
        private VisualElement sourceElement;
        private Vector2 pressPosition;
        private IVisualElementScheduledItem snapBack;

        /// <param name="documentRoot">The root of the prep document: pieces are dragged from the prep screen and from the unit card beside it.</param>
        /// <param name="root">The prep screen, which holds the board cursor.</param>
        public GearDragger(VisualElement documentRoot, VisualElement root, BattleFlow loop, UnitSelection selection, PrepCommands commands, BoardPicker board, BenchView bench, ShopView shop, ArmoryStrip armory, GearPictures pictures, GearTooltip tooltip, PlacementSettings settings, GearFeedbackSettings feedbackSettings)
        {
            this.documentRoot = documentRoot;
            this.loop = loop;
            this.selection = selection;
            this.commands = commands;
            this.board = board;
            this.bench = bench;
            this.shop = shop;
            this.armory = armory;
            this.pictures = pictures;
            this.tooltip = tooltip;
            this.feedbackSettings = feedbackSettings;
            cursor = new DropCursor(root, board, settings);
            ghost = documentRoot.Q("gear-ghost");
            warning = documentRoot.Q<Label>("gear-warning");

            documentRoot.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            documentRoot.RegisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            documentRoot.RegisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
            documentRoot.RegisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (loop.Phase != BattlePhase.Prep || evt.button != 0 || !TryGetLocation(evt.target as VisualElement, out GearLocation location, out VisualElement carrier))
            {
                return;
            }

            isPressed = true;
            pointerId = evt.pointerId;
            source = location;
            sourceElement = carrier;
            pressPosition = evt.position;
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (!isPressed || evt.pointerId != pointerId)
            {
                return;
            }

            Vector2 point = evt.position;
            if (!isDragging)
            {
                if ((point - pressPosition).sqrMagnitude < DRAG_START_DISTANCE * DRAG_START_DISTANCE)
                {
                    return;
                }

                BeginDrag();
            }

            UpdateDrag(point);
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (!isPressed || evt.pointerId != pointerId)
            {
                return;
            }

            if (isDragging)
            {
                bool isLanded = Drop(evt.position);
                EndDrag(isLanded);
            }

            isPressed = false;
        }

        private void OnPointerCaptureOut(PointerCaptureOutEvent evt)
        {
            if (isDragging)
            {
                EndDrag(false);
            }

            isPressed = false;
        }

        private void BeginDrag()
        {
            isDragging = true;
            tooltip.Hide();
            snapBack?.Pause();
            documentRoot.CapturePointer(pointerId);
            pictures.Show(ghost, PieceAt(source));
            ghost.style.display = DisplayStyle.Flex;
        }

        private void UpdateDrag(Vector2 point)
        {
            ghost.style.left = point.x - ghost.resolvedStyle.width * 0.5f;
            ghost.style.top = point.y - ghost.resolvedStyle.height * 0.5f;
            ClearMarks();

            if (shop.Contains(point))
            {
                shop.ShowSellPreview(true, loop.State.Gear.Find(PieceAt(source)).SellPrice);
                return;
            }

            if (armory.Contains(point))
            {
                armory.ShowDropTarget(source.IsWorn);
                return;
            }

            if (!TryGetUnitAt(point, out Slot target) || IsWearer(target))
            {
                return;
            }

            bool isAllowed = Check(target) == PrepResult.Ok;
            Rect rect;
            if (target.IsBench)
            {
                bench.ShowDropTarget(target, isAllowed);
                rect = bench.RectOf(target);
            }
            else
            {
                cursor.Show(target.Cell, isAllowed);
                rect = board.PanelRectOf(target.Cell);
            }

            ShowWarning(target, rect);
        }

        /// <summary>Acts on a drop at a panel point. True when the piece landed somewhere new (the feedback then takes its picture on).</summary>
        private bool Drop(Vector2 point)
        {
            if (shop.Contains(point))
            {
                return commands.SellGear(source, point) == PrepResult.Ok;
            }

            if (armory.Contains(point))
            {
                return source.IsWorn && commands.UnequipGear(source.Unit, source.Index, point) == PrepResult.Ok;
            }

            if (!TryGetUnitAt(point, out Slot target) || IsWearer(target))
            {
                return false;
            }

            PrepResult result = source.IsWorn ? commands.MoveGear(source.Unit, source.Index, target, point) : commands.EquipGear(source.Index, target, point);
            if (result != PrepResult.Ok)
            {
                return false;
            }

            selection.Select(target);
            return true;
        }

        private void EndDrag(bool isLanded)
        {
            isDragging = false;
            documentRoot.ReleasePointer(pointerId);
            ClearMarks();
            if (isLanded)
            {
                HideGhost();
            }
            else
            {
                SnapBack();
            }
        }

        /// <summary>The dragged picture glides back to the chip or slot it was picked up from, then hides.</summary>
        private void SnapBack()
        {
            Rect home = sourceElement != null && sourceElement.panel != null ? sourceElement.worldBound : new Rect(float.NaN, float.NaN, 0f, 0f);
            if (float.IsNaN(home.x))
            {
                HideGhost();
                return;
            }

            Vector2 size = new Vector2(ghost.resolvedStyle.width, ghost.resolvedStyle.height);
            Vector2 start = new Vector2(ghost.resolvedStyle.left, ghost.resolvedStyle.top);
            Vector2 end = home.center - size * 0.5f;
            snapBack = PanelTween.Run(
                ghost,
                feedbackSettings.SnapBackSeconds,
                progress =>
                {
                    Vector2 at = Vector2.Lerp(start, end, Easing.OutCubic(progress));
                    ghost.style.left = at.x;
                    ghost.style.top = at.y;
                },
                HideGhost);
        }

        private void HideGhost()
        {
            if (!isDragging)
            {
                ghost.style.display = DisplayStyle.None;
            }
        }

        private void ClearMarks()
        {
            shop.ShowSellPreview(false);
            armory.ShowDropTarget(false);
            bench.ShowDropTarget(null);
            cursor.Hide();
            warning.style.display = DisplayStyle.None;
        }

        /// <summary>Shows "No effect: ..." over the target unit when the dragged piece would do nothing on it.</summary>
        private void ShowWarning(Slot target, Rect rect)
        {
            OwnedUnit unit = loop.State.Roster.Get(target);
            GearCatalogEntry entry = loop.State.Gear.Find(PieceAt(source));
            GearNoEffect reason = GearUse.NoEffectReason(entry.Piece, loop.Catalog.DefinitionOf(unit.Entry.Id, unit.Form));
            if (reason == GearNoEffect.None)
            {
                return;
            }

            warning.text = GearText.NoEffectLine(reason);
            warning.style.left = rect.center.x;
            warning.style.top = rect.y - WARNING_GAP;
            warning.style.display = DisplayStyle.Flex;
        }

        private PrepResult Check(Slot target)
        {
            return source.IsWorn ? loop.State.CheckMoveGear(source.Unit, source.Index, target) : loop.State.CheckEquipGear(source.Index, target);
        }

        /// <summary>Whether <paramref name="slot"/> is the unit already wearing the dragged piece: dropping it back there does nothing.</summary>
        private bool IsWearer(Slot slot)
        {
            return source.IsWorn && slot.Equals(source.Unit);
        }

        private OwnedGear PieceAt(GearLocation location)
        {
            return location.IsWorn ? loop.State.Roster.Get(location.Unit).Gear[location.Index] : loop.State.Armory.Pieces[location.Index];
        }

        /// <summary>Finds the player's unit under a panel point, on the bench or the board.</summary>
        private bool TryGetUnitAt(Vector2 point, out Slot slot)
        {
            if (!bench.TryGetSlot(point, out slot))
            {
                if (!board.TryGetOwnCell(point, out Cell cell))
                {
                    return false;
                }

                slot = Slot.Board(cell);
            }

            return loop.State.Roster.Get(slot) != null;
        }

        /// <summary>The gear location carried by an element or the nearest of its parents.</summary>
        private static bool TryGetLocation(VisualElement element, out GearLocation location, out VisualElement carrier)
        {
            for (VisualElement current = element; current != null; current = current.parent)
            {
                if (current.userData is GearLocation found)
                {
                    location = found;
                    carrier = current;
                    return true;
                }
            }

            location = default;
            carrier = null;
            return false;
        }
    }
}
