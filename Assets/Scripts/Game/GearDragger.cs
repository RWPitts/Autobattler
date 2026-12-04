using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// Mouse control of gear while the player may act on the party (<see cref="PartyContext.CanAct"/>). Any element
    /// carrying a <see cref="GearLocation"/> as its user data (an Armory chip, a filled slot on the unit card or a unit
    /// list row) can be dragged: dropping it on one of the player's units (<see cref="IUnitTargets"/>) puts it on that
    /// unit, on the Armory strip takes it off, and on the sell area, where there is one (the prep row), sells it (a worn
    /// piece is taken off and sold in one drop). Over a unit the target is marked green or red, with a warning when the piece would do nothing on it. A drop
    /// that is refused or lands on nothing snaps the picture back to where it came from.
    /// </summary>
    public sealed class GearDragger
    {
        private const float DRAG_START_DISTANCE = 10f;
        private const float WARNING_GAP = 8f;

        private readonly VisualElement documentRoot;
        private readonly PartyContext party;
        private readonly UnitSelection selection;
        private readonly PrepCommands commands;
        private readonly IUnitTargets targets;
        private readonly ShopView sellArea;
        private readonly ArmoryStrip armory;
        private readonly GearPictures pictures;
        private readonly GearTooltip tooltip;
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

        /// <param name="documentRoot">The root of the screen's document: pieces are dragged from anywhere on it (the screen, the unit card, the unit list).</param>
        /// <param name="targets">The player's units a piece can be dropped on.</param>
        /// <param name="sellArea">Where a dropped piece is sold, or null where gear can't be sold (the map).</param>
        public GearDragger(VisualElement documentRoot, PartyContext party, UnitSelection selection, PrepCommands commands, IUnitTargets targets, ShopView sellArea, ArmoryStrip armory, GearPictures pictures, GearTooltip tooltip, GearFeedbackSettings feedbackSettings)
        {
            this.documentRoot = documentRoot;
            this.party = party;
            this.selection = selection;
            this.commands = commands;
            this.targets = targets;
            this.sellArea = sellArea;
            this.armory = armory;
            this.pictures = pictures;
            this.tooltip = tooltip;
            this.feedbackSettings = feedbackSettings;
            ghost = documentRoot.Q("gear-ghost");
            warning = documentRoot.Q<Label>("gear-warning");

            documentRoot.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            documentRoot.RegisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            documentRoot.RegisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
            documentRoot.RegisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (!party.CanAct || evt.button != 0 || !TryGetLocation(evt.target as VisualElement, out GearLocation location, out VisualElement carrier))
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
            targets.FollowDrag(point);

            if (IsOverSellArea(point))
            {
                sellArea.ShowSellPreview(true, party.State.Gear.Find(PieceAt(source)).SellPrice);
                return;
            }

            if (armory.Contains(point))
            {
                armory.ShowDropTarget(source.IsWorn);
                return;
            }

            if (!targets.TryGetUnitAt(point, out Slot target, out Rect rect) || IsWearer(target))
            {
                return;
            }

            targets.ShowDropTarget(point, Check(target) == PrepResult.Ok);
            ShowWarning(target, rect);
        }

        /// <summary>Acts on a drop at a panel point. True when the piece landed somewhere new (the feedback then takes its picture on).</summary>
        private bool Drop(Vector2 point)
        {
            if (IsOverSellArea(point))
            {
                return commands.SellGear(source, point) == PrepResult.Ok;
            }

            if (armory.Contains(point))
            {
                return source.IsWorn && commands.UnequipGear(source.Unit, source.Index, point) == PrepResult.Ok;
            }

            if (!targets.TryGetUnitAt(point, out Slot target, out _) || IsWearer(target))
            {
                return false;
            }

            PrepResult result = source.IsWorn ? commands.MoveGear(source.Unit, source.Index, target, point) : commands.EquipGear(source.Index, target, point);
            if (result != PrepResult.Ok)
            {
                return false;
            }

            if (targets.IsOverList(point))
            {
                selection.Clear();
            }
            else
            {
                selection.Select(target);
            }

            return true;
        }

        private void EndDrag(bool isLanded)
        {
            isDragging = false;
            documentRoot.ReleasePointer(pointerId);
            ClearMarks();
            targets.FollowDrag(null);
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
            sellArea?.ShowSellPreview(false);
            armory.ShowDropTarget(false);
            targets.ClearDropTargets();
            warning.style.display = DisplayStyle.None;
        }

        /// <summary>Shows "No effect: ..." over the target unit when the dragged piece would do nothing on it.</summary>
        private void ShowWarning(Slot target, Rect rect)
        {
            OwnedUnit unit = party.State.Roster.Get(target);
            GearCatalogEntry entry = party.State.Gear.Find(PieceAt(source));
            GearNoEffect reason = GearUse.NoEffectReason(entry.Piece, party.Catalog.DefinitionOf(unit.Entry.Id, unit.Form));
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
            return source.IsWorn ? party.State.CheckMoveGear(source.Unit, source.Index, target) : party.State.CheckEquipGear(source.Index, target);
        }

        /// <summary>Whether <paramref name="slot"/> is the unit already wearing the dragged piece: dropping it back there does nothing.</summary>
        private bool IsWearer(Slot slot)
        {
            return source.IsWorn && slot.Equals(source.Unit);
        }

        private OwnedGear PieceAt(GearLocation location)
        {
            return location.IsWorn ? party.State.Roster.Get(location.Unit).Gear[location.Index] : party.State.Armory.Pieces[location.Index];
        }

        private bool IsOverSellArea(Vector2 point)
        {
            return sellArea != null && sellArea.Contains(point);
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
