using System;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// Mouse control of the Dice tab's faces: any die face or spare face is pressed and dragged, a ghost tile following the
    /// pointer. A spare dropped on a die face takes its place (<see cref="RunState.PlaceSpare"/>), as does a die face
    /// dropped on a spare, and a die face dropped on another die face swaps the two (<see cref="RunState.SwapFaces"/>).
    /// A drop anywhere else changes nothing; a refused one plays the error sound and says why.
    /// </summary>
    public sealed class FaceDragger
    {
        private const float DRAG_START_DISTANCE = 10f;

        private readonly VisualElement area;
        private readonly FaceTile ghost;
        private readonly MapDiceTab tab;
        private readonly Func<RunState> run;
        private readonly Toast toast;
        private readonly SoundPlayer sounds;

        private bool isPressed;
        private bool isDragging;
        private int pointerId;
        private FaceSpot source;
        private Vector2 pressPosition;

        /// <param name="area">The Dice tab's overlay: faces are pressed and dragged anywhere on it.</param>
        /// <param name="ghost">The tile that follows the pointer while a face is dragged.</param>
        /// <param name="tab">Finds the face under a point.</param>
        public FaceDragger(VisualElement area, FaceTile ghost, MapDiceTab tab, Func<RunState> run, Toast toast, SoundPlayer sounds)
        {
            this.area = area;
            this.ghost = ghost;
            this.tab = tab;
            this.run = run;
            this.toast = toast;
            this.sounds = sounds;

            area.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            area.RegisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            area.RegisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
            area.RegisterCallback<PointerCaptureOutEvent>(_ => Cancel());
        }

        /// <summary>Lets go of a pressed or dragged face without dropping it.</summary>
        public void Cancel()
        {
            if (isDragging)
            {
                isDragging = false;
                area.ReleasePointer(pointerId);
            }

            isPressed = false;
            ghost.Element.style.display = DisplayStyle.None;
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (evt.button != 0 || run() == null || !MapDiceTab.TryGetSpotOf(evt.target as VisualElement, out FaceSpot spot))
            {
                return;
            }

            isPressed = true;
            pointerId = evt.pointerId;
            source = spot;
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

            MoveGhost(point);
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (!isPressed || evt.pointerId != pointerId)
            {
                return;
            }

            bool wasDragging = isDragging;
            Cancel();
            if (wasDragging)
            {
                Drop(evt.position);
            }
        }

        private void BeginDrag()
        {
            isDragging = true;
            area.CapturePointer(pointerId);
            ghost.Show(FaceAt(source));
            ghost.Element.style.display = DisplayStyle.Flex;
        }

        private void MoveGhost(Vector2 point)
        {
            Vector2 local = area.WorldToLocal(point);
            ghost.Element.style.left = local.x - ghost.Element.resolvedStyle.width * 0.5f;
            ghost.Element.style.top = local.y - ghost.Element.resolvedStyle.height * 0.5f;
        }

        /// <summary>Acts on a drop at a panel point; the run's change redraws the tab.</summary>
        private void Drop(Vector2 point)
        {
            if (!tab.TryGetSpotAt(point, out FaceSpot target) || target.Equals(source) || (source.IsSpare && target.IsSpare))
            {
                return;
            }

            RunState current = run();
            RunResult result = source.IsSpare ? current.PlaceSpare(source.Index, target.Index)
                : target.IsSpare ? current.PlaceSpare(target.Index, source.Index)
                : current.SwapFaces(source.Index, target.Index);
            if (result == RunResult.Ok)
            {
                return;
            }

            sounds.Play(SoundCue.Error);
            toast.Show(result == RunResult.InvalidChoice
                ? GameText.Format("dice_tab.error.gold_gear", RunRules.GOLD_GEAR_FACES_PER_DIE)
                : RunMessages.For(result));
        }

        private DieFace FaceAt(FaceSpot spot)
        {
            DiceTray dice = run().Prep.Dice;
            return spot.IsSpare ? dice.SpareFaces[spot.Index] : dice.FaceOf(spot.Index);
        }
    }
}
