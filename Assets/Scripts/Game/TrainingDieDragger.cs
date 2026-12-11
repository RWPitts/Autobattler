using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// Claims a Training die by drag during prep: the player presses a die showing a Training or Big Training face, drags
    /// its scroll over one of their units (<see cref="IUnitTargets"/>, marked green when it can be trained, red when not)
    /// and lets go on it. A drop anywhere else glides the scroll back to its die with nothing used. The press is kept
    /// from the die's button, which would take the pointer and its moves; a press that never moves is a tap, which
    /// only says to drag.
    /// </summary>
    public sealed class TrainingDieDragger
    {
        private const float DRAG_START_DISTANCE = 10f;
        private const string ART_CLASS = "face-art";

        private readonly VisualElement documentRoot;
        private readonly BattleFlow loop;
        private readonly DiceTrayView tray;
        private readonly PrepCommands commands;
        private readonly IUnitTargets targets;
        private readonly float snapBackSeconds;
        private readonly VisualElement ghost;

        private bool isPressed;
        private bool isDragging;
        private int pointerId;
        private int die;
        private Vector2 pressPosition;
        private IVisualElementScheduledItem snapBack;

        /// <param name="documentRoot">The root of the screen's document: the scroll is dragged over all of it.</param>
        /// <param name="targets">The player's units a scroll can be dropped on.</param>
        /// <param name="snapBackSeconds">Real seconds a missed drop takes to glide back to its die.</param>
        public TrainingDieDragger(VisualElement documentRoot, BattleFlow loop, DiceTrayView tray, PrepCommands commands, IUnitTargets targets, float snapBackSeconds)
        {
            this.documentRoot = documentRoot;
            this.loop = loop;
            this.tray = tray;
            this.commands = commands;
            this.targets = targets;
            this.snapBackSeconds = snapBackSeconds;
            ghost = new VisualElement { pickingMode = PickingMode.Ignore };
            ghost.AddToClassList(ART_CLASS);
            ghost.style.position = Position.Absolute;
            ghost.style.display = DisplayStyle.None;
            documentRoot.Add(ghost);

            documentRoot.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            documentRoot.RegisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            documentRoot.RegisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
            documentRoot.RegisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
        }

        private PrepState State => loop.State;

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (loop.Phase != BattlePhase.Prep || evt.button != 0 || !tray.IsInputOpen)
            {
                return;
            }

            int pressed = tray.DieOf(evt.target as VisualElement);
            if (pressed < 0 || !State.Dice.Shows(pressed) || !State.Dice.ThrownFace(pressed).IsTraining)
            {
                return;
            }

            isPressed = true;
            pointerId = evt.pointerId;
            die = pressed;
            pressPosition = evt.position;
            evt.StopPropagation();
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

            isPressed = false;
            if (isDragging)
            {
                EndDrag(Drop(evt.position));
            }
            else
            {
                commands.Claim(die);
            }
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
            snapBack?.Pause();
            documentRoot.CapturePointer(pointerId);
            Rect icon = tray.IconRect(die);
            ghost.style.width = icon.width;
            ghost.style.height = icon.height;
            FaceLook.ShowArt(ghost, State.Dice.ThrownFace(die).Kind);
            ghost.style.display = DisplayStyle.Flex;
            ghost.BringToFront();
        }

        private void UpdateDrag(Vector2 point)
        {
            ghost.style.left = point.x - ghost.resolvedStyle.width * 0.5f;
            ghost.style.top = point.y - ghost.resolvedStyle.height * 0.5f;
            targets.ClearDropTargets();
            targets.FollowDrag(point);
            if (targets.TryGetUnitAt(point, out Slot target, out _))
            {
                targets.ShowDropTarget(point, State.CheckClaimTraining(die, target, out _) == PrepResult.Ok);
            }
        }

        /// <summary>Trains the unit under the drop point with the die. True when the claim went through.</summary>
        private bool Drop(Vector2 point)
        {
            return targets.TryGetUnitAt(point, out Slot target, out _) && commands.ClaimTraining(die, target) == PrepResult.Ok;
        }

        private void EndDrag(bool isClaimed)
        {
            isDragging = false;
            documentRoot.ReleasePointer(pointerId);
            targets.ClearDropTargets();
            targets.FollowDrag(null);
            if (isClaimed)
            {
                HideGhost();
            }
            else
            {
                SnapBack();
            }
        }

        /// <summary>The scroll glides back to its die, then hides.</summary>
        private void SnapBack()
        {
            Vector2 size = new Vector2(ghost.resolvedStyle.width, ghost.resolvedStyle.height);
            Vector2 start = new Vector2(ghost.resolvedStyle.left, ghost.resolvedStyle.top);
            Vector2 end = tray.IconRect(die).center - size * 0.5f;
            snapBack = PanelTween.Run(
                ghost,
                snapBackSeconds,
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
    }
}
