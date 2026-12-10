using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// Mouse control of the player's units. Pressing a unit on the board or the bench selects it; dragging it moves a
    /// copy of its shape with the pointer and dropping it on a board cell or bench slot moves it there (swapping with a
    /// unit already there), dropping it on an eligible classmate trains that unit (a label previews the XP and rank),
    /// and dropping it on the prep row releases it. A unit list row stands
    /// for its board unit: dropping a copy on it trains that unit (and clears the selection, so the card leaves the list in
    /// view), and dropping anything else there does nothing.
    /// Everything is worked out from pointer positions on the UI panel, so board cells (drawn in the world) and UI slots
    /// are treated alike.
    /// </summary>
    public sealed class UnitDragger
    {
        private const float DRAG_START_DISTANCE = 10f;
        private const float TRAIN_LABEL_GAP = 8f;

        private readonly VisualElement root;
        private readonly BattleFlow loop;
        private readonly UnitSelection selection;
        private readonly PrepCommands commands;
        private readonly BoardPicker board;
        private readonly BenchView bench;
        private readonly UnitListView list;
        private readonly ShopView shop;
        private readonly PrepBoardView boardView;
        private readonly BoardFocus focus;
        private readonly VisualElement ghost;
        private readonly VisualElement ghostIcon;
        private readonly DropCursor cursor;
        private readonly Label trainPreview;
        private readonly VisualElement boardTrainingTargets;

        private bool isPressed;
        private bool isDragging;
        private int pointerId;
        private Slot source;
        private Vector2 pressPosition;

        public UnitDragger(VisualElement root, BattleFlow loop, UnitSelection selection, PrepCommands commands, BoardPicker board, BenchView bench, UnitListView list, ShopView shop, PrepBoardView boardView, BoardFocus focus, PlacementSettings settings)
        {
            this.focus = focus;
            this.root = root;
            this.loop = loop;
            this.selection = selection;
            this.commands = commands;
            this.board = board;
            this.bench = bench;
            this.list = list;
            this.shop = shop;
            this.boardView = boardView;
            ghost = root.Q("drag-ghost");
            ghostIcon = ghost.Q("drag-ghost-icon");
            cursor = new DropCursor(root, board, settings);
            trainPreview = root.Q<Label>("train-preview");
            boardTrainingTargets = root.Q("board-training-targets");

            root.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (loop.Phase != BattlePhase.Prep || evt.button != 0)
            {
                return;
            }

            Vector2 point = evt.position;
            if (!TryGetSlotAt(point, out Slot slot))
            {
                if (evt.target == root)
                {
                    selection.Clear();
                }

                return;
            }

            if (loop.State.Roster.Get(slot) == null)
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
            focus.BeginDrag(source);
            root.CapturePointer(pointerId);

            OwnedUnit unit = loop.State.Roster.Get(source);
            UnitAsset asset = loop.Catalog.Get(unit.Entry.Id);
            UnitIcons.ShowShape(ghostIcon, asset.PortraitSprite, asset.IconTint(loop.PlayerColor));
            ghost.style.display = DisplayStyle.Flex;
            bench.ShowTrainingTargets(source);
            list.ShowTrainingTargets(source);
            RefreshTrainingTargets();

            if (source.IsBench)
            {
                bench.ShowLifted(source);
            }
            else
            {
                boardView.HideUnitAt(source.Cell);
            }
        }

        private void UpdateDrag(Vector2 point)
        {
            ghost.style.left = point.x - ghost.resolvedStyle.width * 0.5f;
            ghost.style.top = point.y - ghost.resolvedStyle.height * 0.5f;
            list.FollowDrag(point);
            list.ShowDropTarget(null);

            if (shop.Contains(point))
            {
                focus.SetDragCell(null);
                shop.ShowReleasePreview(true, loop.ReleaseRefund(loop.State.Roster.Get(source)));
                bench.ShowDropTarget(null);
                cursor.Hide();
                trainPreview.style.display = DisplayStyle.None;
                return;
            }

            shop.ShowReleasePreview(false);
            if (list.TryGetRow(point, out Slot row))
            {
                ShowRowTarget(row);
                return;
            }

            Slot? target = TryGetSlotAt(point, out Slot slot) ? slot : (Slot?)null;
            focus.SetDragCell(target.HasValue && !target.Value.IsBench ? target.Value.Cell : (Cell?)null);
            bool isLandingBack = target.HasValue && target.Value.Equals(source);
            bool isAllowed = target.HasValue && (isLandingBack
                || loop.State.CheckTrain(source, target.Value, out _) == PrepResult.Ok
                || loop.State.CheckMove(source, target.Value) == PrepResult.Ok);
            bench.ShowDropTarget(isLandingBack ? null : target, isAllowed);
            ShowTrainPreview(target, target.HasValue ? SlotRect(target.Value) : default);

            if (target.HasValue && !target.Value.IsBench && !isLandingBack)
            {
                cursor.Show(target.Value.Cell, isAllowed);
            }
            else if (!target.HasValue && board.TryGetEnemyCell(point, out Cell enemyCell))
            {
                cursor.Show(enemyCell, false);
            }
            else
            {
                cursor.Hide();
            }
        }

        private void Drop(Vector2 point)
        {
            if (shop.Contains(point))
            {
                if (commands.Release(source) == PrepResult.Ok)
                {
                    selection.Clear();
                }

                return;
            }

            if (list.TryGetRow(point, out Slot row))
            {
                if (!row.Equals(source) && loop.State.CheckTrain(source, row, out _) == PrepResult.Ok && commands.Train(source, row) == PrepResult.Ok)
                {
                    selection.Clear();
                }

                return;
            }

            if (!TryGetSlotAt(point, out Slot target) || target.Equals(source))
            {
                return;
            }

            PrepResult result = loop.State.CheckTrain(source, target, out _) == PrepResult.Ok ? commands.Train(source, target) : commands.Move(source, target);
            if (result == PrepResult.Ok)
            {
                selection.Select(target);
            }
        }

        private void EndDrag()
        {
            isDragging = false;
            focus.EndDrag();
            root.ReleasePointer(pointerId);
            ghost.style.display = DisplayStyle.None;
            cursor.Hide();
            shop.ShowReleasePreview(false);
            trainPreview.style.display = DisplayStyle.None;
            bench.ShowDropTarget(null);
            bench.ShowLifted(null);
            bench.ShowTrainingTargets(null);
            list.ShowDropTarget(null);
            list.ShowTrainingTargets(null);
            list.FollowDrag(null);
            boardTrainingTargets.Clear();
            boardView.ShowAllUnits();
        }

        public void Cancel()
        {
            isPressed = false;
            if (isDragging)
            {
                EndDrag();
            }
        }

        public void RefreshTrainingTargets()
        {
            if (!isDragging)
            {
                return;
            }

            boardTrainingTargets.Clear();
            foreach (Slot slot in list.Slots)
            {
                if (loop.State.CheckTrain(source, slot, out _) != PrepResult.Ok)
                {
                    continue;
                }

                Rect rect = board.PanelRectOf(slot.Cell);
                var marker = new VisualElement { pickingMode = PickingMode.Ignore };
                marker.AddToClassList("training-board-target");
                marker.style.left = rect.x;
                marker.style.top = rect.y;
                marker.style.width = rect.width;
                marker.style.height = rect.height;
                boardTrainingTargets.Add(marker);
            }
        }

        /// <summary>Over a unit list row only training happens: the row is marked green when the dragged unit would train it, red when not, and the training label shows over it.</summary>
        private void ShowRowTarget(Slot row)
        {
            focus.SetDragCell(null);
            bench.ShowDropTarget(null);
            cursor.Hide();
            if (row.Equals(source))
            {
                trainPreview.style.display = DisplayStyle.None;
                return;
            }

            list.ShowDropTarget(row, loop.State.CheckTrain(source, row, out _) == PrepResult.Ok);
            ShowTrainPreview(row, list.RectOf(row));
        }

        /// <summary>Shows "+N XP → Level L" (and "Promotes!" under it when it opens a promotion pick) over the unit (at <paramref name="rect"/>) the dragged one would train when dropped on it, and hides the label for any other target.</summary>
        private void ShowTrainPreview(Slot? target, Rect rect)
        {
            if (!target.HasValue || loop.State.CheckTrain(source, target.Value, out TrainInfo preview) != PrepResult.Ok)
            {
                trainPreview.style.display = DisplayStyle.None;
                return;
            }

            string noteKey = PromotionCards.TrainNoteKey(preview);
            trainPreview.text = GameText.Format("train.preview", preview.XpGained, preview.RankAfter)
                + (noteKey == null ? string.Empty : "\n" + GameText.Get(noteKey));
            trainPreview.style.left = rect.center.x;
            trainPreview.style.top = rect.y - TRAIN_LABEL_GAP;
            trainPreview.style.display = DisplayStyle.Flex;
        }

        private Rect SlotRect(Slot slot)
        {
            return slot.IsBench ? bench.RectOf(slot) : board.PanelRectOf(slot.Cell);
        }

        private bool TryGetSlotAt(Vector2 point, out Slot slot)
        {
            if (bench.TryGetSlot(point, out slot))
            {
                return true;
            }

            if (board.TryGetOwnCell(point, out Cell cell))
            {
                slot = Slot.Board(cell);
                return true;
            }

            slot = default;
            return false;
        }
    }
}
