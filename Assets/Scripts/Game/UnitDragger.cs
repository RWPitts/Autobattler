using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// Mouse control of the player's units. Pressing a unit on the board or the bench selects it; dragging it moves a
    /// copy of its shape with the pointer and dropping it on a board cell or bench slot moves it there (swapping with a
    /// unit already there), dropping it on a unit of the same kind trains that unit with it (a label shows the XP and
    /// rank the training would give before release), and dropping it on the shop row sells it. Everything is worked out from pointer positions
    /// on the UI panel, so board cells (drawn in the world) and UI slots are treated alike.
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
        private readonly ShopView shop;
        private readonly PrepBoardView boardView;
        private readonly BoardFocus focus;
        private readonly PlacementSettings settings;
        private readonly VisualElement ghost;
        private readonly VisualElement ghostIcon;
        private readonly VisualElement cursor;
        private readonly Label trainPreview;

        private bool isPressed;
        private bool isDragging;
        private int pointerId;
        private Slot source;
        private Vector2 pressPosition;

        public UnitDragger(VisualElement root, BattleFlow loop, UnitSelection selection, PrepCommands commands, BoardPicker board, BenchView bench, ShopView shop, PrepBoardView boardView, BoardFocus focus, PlacementSettings settings)
        {
            this.settings = settings;
            this.focus = focus;
            this.root = root;
            this.loop = loop;
            this.selection = selection;
            this.commands = commands;
            this.board = board;
            this.bench = bench;
            this.shop = shop;
            this.boardView = boardView;
            ghost = root.Q("drag-ghost");
            ghostIcon = ghost.Q("drag-ghost-icon");
            cursor = root.Q("board-cursor");
            trainPreview = root.Q<Label>("train-preview");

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

            bool overShop = shop.Contains(point);
            if (overShop)
            {
                focus.SetDragCell(null);
                shop.ShowSellPreview(true, loop.State.Roster.Get(source).SellPrice);
                bench.ShowDropTarget(null);
                cursor.style.display = DisplayStyle.None;
                trainPreview.style.display = DisplayStyle.None;
                return;
            }

            shop.ShowSellPreview(false);
            Slot? target = TryGetSlotAt(point, out Slot slot) ? slot : (Slot?)null;
            focus.SetDragCell(target.HasValue && !target.Value.IsBench ? target.Value.Cell : (Cell?)null);
            bool isLandingBack = target.HasValue && target.Value.Equals(source);
            bool isAllowed = target.HasValue && (isLandingBack || loop.State.CheckMove(source, target.Value) == PrepResult.Ok);
            bench.ShowDropTarget(isLandingBack ? null : target, isAllowed);
            ShowTrainPreview(target);

            if (target.HasValue && !target.Value.IsBench && !isLandingBack)
            {
                PlaceCursor(target.Value.Cell, isAllowed);
            }
            else if (!target.HasValue && board.TryGetEnemyCell(point, out Cell enemyCell))
            {
                PlaceCursor(enemyCell, false);
            }
            else
            {
                cursor.style.display = DisplayStyle.None;
            }
        }

        private void Drop(Vector2 point)
        {
            if (shop.Contains(point))
            {
                if (commands.Sell(source) == PrepResult.Ok)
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
            cursor.style.display = DisplayStyle.None;
            shop.ShowSellPreview(false);
            trainPreview.style.display = DisplayStyle.None;
            bench.ShowDropTarget(null);
            bench.ShowLifted(null);
            boardView.ShowAllUnits();
        }

        /// <summary>Shows "+N XP → Rank R" (and "Promotes!" or "Masters!" under it when it does) over the unit the dragged one would train when dropped on it, and hides the label for any other target.</summary>
        private void ShowTrainPreview(Slot? target)
        {
            if (!target.HasValue || loop.State.CheckTrain(source, target.Value, out TrainInfo preview) != PrepResult.Ok)
            {
                trainPreview.style.display = DisplayStyle.None;
                return;
            }

            string noteKey = PromotionCards.TrainNoteKey(preview);
            trainPreview.text = GameText.Format("train.preview", preview.XpGained, preview.RankAfter)
                + (noteKey == null ? string.Empty : "\n" + GameText.Get(noteKey));
            Rect rect = target.Value.IsBench ? bench.RectOf(target.Value) : board.PanelRectOf(target.Value.Cell);
            trainPreview.style.left = rect.center.x;
            trainPreview.style.top = rect.y - TRAIN_LABEL_GAP;
            trainPreview.style.display = DisplayStyle.Flex;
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

        private void PlaceCursor(Cell cell, bool isAllowed)
        {
            cursor.style.borderTopColor = cursor.style.borderBottomColor = cursor.style.borderLeftColor = cursor.style.borderRightColor = settings.HighlightColor(isAllowed);
            cursor.style.backgroundColor = settings.HighlightFill(isAllowed);
            Rect rect = board.PanelRectOf(cell);
            cursor.style.left = rect.x;
            cursor.style.top = rect.y;
            cursor.style.width = rect.width;
            cursor.style.height = rect.height;
            cursor.style.display = DisplayStyle.Flex;
        }
    }
}
