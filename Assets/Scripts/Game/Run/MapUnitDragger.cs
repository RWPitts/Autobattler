using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// Mouse control of the bench on the map. Pressing a bench unit selects it; dragging it moves a copy of its shape with
    /// the pointer, and dropping it on an eligible classmate (a unit list row or another bench unit) trains that unit
    /// with it, with a label showing the XP and rank the training would give before release. Units are not moved between
    /// the bench and the board on the map, and are released with the card's button, so any other drop does nothing.
    /// Pressing anywhere outside the party's views and the unit card clears the selection.
    /// </summary>
    public sealed class MapUnitDragger
    {
        private const float DRAG_START_DISTANCE = 10f;
        private const float TRAIN_LABEL_GAP = 8f;

        private readonly VisualElement root;
        private readonly PartyContext party;
        private readonly UnitSelection selection;
        private readonly PrepCommands commands;
        private readonly UnitListView list;
        private readonly BenchView bench;
        private readonly VisualElement card;
        private readonly VisualElement ghost;
        private readonly VisualElement ghostIcon;
        private readonly Label trainPreview;

        private bool isPressed;
        private bool isDragging;
        private int pointerId;
        private Slot source;
        private Vector2 pressPosition;

        /// <param name="root">The map screen holding the bench, the unit list, the drag ghost and the training label.</param>
        /// <param name="card">The unit card: pressing it keeps the selection, so its Release button can act on it.</param>
        public MapUnitDragger(VisualElement root, PartyContext party, UnitSelection selection, PrepCommands commands, UnitListView list, BenchView bench, VisualElement card)
        {
            this.root = root;
            this.party = party;
            this.selection = selection;
            this.commands = commands;
            this.list = list;
            this.bench = bench;
            this.card = card;
            ghost = root.Q("drag-ghost");
            ghostIcon = ghost.Q("drag-ghost-icon");
            trainPreview = root.Q<Label>("train-preview");

            root.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (!party.CanAct || evt.button != 0)
            {
                return;
            }

            Vector2 point = evt.position;
            if (!bench.TryGetSlot(point, out Slot slot))
            {
                if (!list.Contains(point) && !IsOverCard(point))
                {
                    selection.Clear();
                }

                return;
            }

            if (party.State.Roster.Get(slot) == null)
            {
                selection.Clear();
                return;
            }

            selection.Select(slot);
            isPressed = true;
            pointerId = evt.pointerId;
            source = slot;
            pressPosition = point;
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
                Drop(evt.position);
                EndDrag();
            }

            isPressed = false;
        }

        private void OnPointerCaptureOut(PointerCaptureOutEvent evt)
        {
            if (isDragging)
            {
                EndDrag();
            }

            isPressed = false;
        }

        private void BeginDrag()
        {
            isDragging = true;
            root.CapturePointer(pointerId);
            OwnedUnit unit = party.State.Roster.Get(source);
            UnitAsset asset = party.Catalog.Get(unit.Entry.Id);
            UnitIcons.ShowShape(ghostIcon, asset.PortraitSprite, asset.IconTint(party.PlayerColor));
            ghost.style.display = DisplayStyle.Flex;
            bench.ShowLifted(source);
            bench.ShowTrainingTargets(source);
            list.ShowTrainingTargets(source);
        }

        private void UpdateDrag(Vector2 point)
        {
            ghost.style.left = point.x - ghost.resolvedStyle.width * 0.5f;
            ghost.style.top = point.y - ghost.resolvedStyle.height * 0.5f;
            list.FollowDrag(point);
            list.ShowDropTarget(null);
            bench.ShowDropTarget(null);
            trainPreview.style.display = DisplayStyle.None;
            if (!TryGetTarget(point, out Slot target, out Rect rect, out bool isRow))
            {
                return;
            }

            bool isAllowed = party.State.CheckTrain(source, target, out TrainInfo preview) == PrepResult.Ok;
            if (isRow)
            {
                list.ShowDropTarget(target, isAllowed);
            }
            else
            {
                bench.ShowDropTarget(target, isAllowed);
            }

            if (isAllowed)
            {
                ShowTrainPreview(preview, rect);
            }
        }

        private void Drop(Vector2 point)
        {
            if (!TryGetTarget(point, out Slot target, out _, out bool isRow) || party.State.CheckTrain(source, target, out _) != PrepResult.Ok)
            {
                return;
            }

            if (commands.Train(source, target) != PrepResult.Ok)
            {
                return;
            }

            if (isRow)
            {
                selection.Clear();
            }
            else
            {
                selection.Select(target);
            }
        }

        private void EndDrag()
        {
            isDragging = false;
            root.ReleasePointer(pointerId);
            ghost.style.display = DisplayStyle.None;
            trainPreview.style.display = DisplayStyle.None;
            bench.ShowDropTarget(null);
            bench.ShowLifted(null);
            bench.ShowTrainingTargets(null);
            list.ShowDropTarget(null);
            list.ShowTrainingTargets(null);
            list.FollowDrag(null);
        }

        public void Cancel()
        {
            isPressed = false;
            if (isDragging)
            {
                EndDrag();
            }
        }

        /// <summary>The unit a drop at a panel point would train: a unit list row, or another unit on the bench.</summary>
        private bool TryGetTarget(Vector2 point, out Slot target, out Rect rect, out bool isRow)
        {
            isRow = list.TryGetRow(point, out target);
            if (isRow)
            {
                rect = list.RectOf(target);
                return true;
            }

            if (bench.TryGetSlot(point, out target) && !target.Equals(source) && party.State.Roster.Get(target) != null)
            {
                rect = bench.RectOf(target);
                return true;
            }

            rect = default;
            return false;
        }

        /// <summary>Shows "+N XP → Level L" (and "Promotes!" under it when it opens a promotion pick) over the unit at <paramref name="rect"/>.</summary>
        private void ShowTrainPreview(TrainInfo preview, Rect rect)
        {
            string noteKey = PromotionCards.TrainNoteKey(preview);
            trainPreview.text = GameText.Format("train.preview", preview.XpGained, preview.RankAfter)
                + (noteKey == null ? string.Empty : "\n" + GameText.Get(noteKey));
            trainPreview.style.left = rect.center.x;
            trainPreview.style.top = rect.y - TRAIN_LABEL_GAP;
            trainPreview.style.display = DisplayStyle.Flex;
        }

        private bool IsOverCard(Vector2 point)
        {
            return card.resolvedStyle.display == DisplayStyle.Flex && card.worldBound.Contains(point);
        }
    }
}
