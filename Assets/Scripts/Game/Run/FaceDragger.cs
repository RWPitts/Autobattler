using System;
using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// Mouse control of the Dice tab's faces: any die face or spare face is pressed and dragged, a ghost tile following the
    /// pointer. A spare dropped on a die face takes its place (<see cref="RunState.PlaceSpare"/>), as does a die face
    /// dropped on a spare, and a die face dropped on another die face swaps the two (<see cref="RunState.SwapFaces"/>).
    /// A drop anywhere else glides the ghost back; a refused one also plays the error sound and says why. What the drag
    /// looks and sounds like is <see cref="DiceTabFeedback"/>.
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
        private readonly DiceTabFeedback feedback;
        private readonly DiceTabFeedbackSettings settings;

        private bool isPressed;
        private int pointerId;
        private FaceSpot source;
        private Vector2 pressPosition;
        private IVisualElementScheduledItem snapBack;

        /// <param name="area">The Dice tab's overlay: faces are pressed and dragged anywhere on it.</param>
        /// <param name="ghost">The tile that follows the pointer while a face is dragged.</param>
        /// <param name="tab">Finds the face under a point.</param>
        public FaceDragger(VisualElement area, FaceTile ghost, MapDiceTab tab, Func<RunState> run, Toast toast, SoundPlayer sounds, DiceTabFeedback feedback, DiceTabFeedbackSettings settings)
        {
            this.area = area;
            this.ghost = ghost;
            this.tab = tab;
            this.run = run;
            this.toast = toast;
            this.sounds = sounds;
            this.feedback = feedback;
            this.settings = settings;

            area.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            area.RegisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            area.RegisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
            area.RegisterCallback<PointerCaptureOutEvent>(_ =>
            {
                if (IsDragging)
                {
                    Cancel();
                }
            });
        }

        /// <summary>Raised when a pressed face starts to move.</summary>
        public event Action OnDragStarted;

        public bool IsDragging { get; private set; }

        /// <summary>Lets go of a pressed or dragged face without dropping it.</summary>
        public void Cancel()
        {
            if (IsDragging)
            {
                IsDragging = false;
                area.ReleasePointer(pointerId);
            }

            isPressed = false;
            feedback.Clear();
            HideGhost();
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (evt.button != 0 || run() == null || !MapDiceTab.TryGetSpotOf(evt.target as VisualElement, out FaceSpot spot))
            {
                return;
            }

            HideGhost();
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
            if (!IsDragging)
            {
                if ((point - pressPosition).sqrMagnitude < DRAG_START_DISTANCE * DRAG_START_DISTANCE)
                {
                    return;
                }

                BeginDrag();
            }

            MoveGhost(point);
            feedback.Hovering(tab.TryGetSpotAt(point, out FaceSpot under) ? under : (FaceSpot?)null);
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (!isPressed || evt.pointerId != pointerId)
            {
                return;
            }

            isPressed = false;
            if (!IsDragging)
            {
                return;
            }

            IsDragging = false;
            area.ReleasePointer(pointerId);
            feedback.Clear();
            Drop(evt.position);
        }

        private void BeginDrag()
        {
            IsDragging = true;
            area.CapturePointer(pointerId);
            ghost.Show(tab.FaceAt(source));
            ghost.Element.style.scale = new Scale(Vector3.one * settings.GhostScale);
            ghost.Element.style.display = DisplayStyle.Flex;
            feedback.PickedUp(source, Targets());
            OnDragStarted?.Invoke();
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
            if (!tab.TryGetSpotAt(point, out FaceSpot target) || !IsMove(target))
            {
                SnapBack();
                return;
            }

            RunResult check = Check(target);
            if (check != RunResult.Ok)
            {
                feedback.Refused(DieToBreak(target));
                SnapBack();
                sounds.Play(SoundCue.Error);
                toast.Show(check == RunResult.InvalidChoice
                    ? GameText.Format("dice_tab.error.gold_gear", RunRules.GOLD_GEAR_FACES_PER_DIE)
                    : RunMessages.For(check));
                return;
            }

            DieFace moved = tab.FaceAt(source);
            DieFace replaced = tab.FaceAt(target);
            Color color = feedback.BurstColorOf(ghost.Element, moved);
            Rect landingRect = tab.TileOf(target).worldBound;
            Rect homeRect = tab.TileOf(source).worldBound;
            HideGhost();
            Apply(target);
            feedback.Landed(target, landingRect, color, source, homeRect, replaced);
        }

        /// <summary>The faces the picked-up one could be dropped on now.</summary>
        private IEnumerable<FaceSpot> Targets()
        {
            foreach (FaceSpot target in tab.ShownSpots())
            {
                if (IsMove(target) && Check(target) == RunResult.Ok)
                {
                    yield return target;
                }
            }
        }

        /// <summary>Whether a drop on <paramref name="target"/> is a move at all: not on itself, and not one spare on another.</summary>
        private bool IsMove(FaceSpot target)
        {
            return !target.Equals(source) && !(source.IsSpare && target.IsSpare);
        }

        private RunResult Check(FaceSpot target)
        {
            RunState current = run();
            return source.IsSpare ? current.CheckPlaceSpare(source.Index, target.Index)
                : target.IsSpare ? current.CheckPlaceSpare(target.Index, source.Index)
                : current.CheckSwapFaces(source.Index, target.Index);
        }

        private void Apply(FaceSpot target)
        {
            RunState current = run();
            if (source.IsSpare)
            {
                current.PlaceSpare(source.Index, target.Index);
            }
            else if (target.IsSpare)
            {
                current.PlaceSpare(target.Index, source.Index);
            }
            else
            {
                current.SwapFaces(source.Index, target.Index);
            }
        }

        /// <summary>The die (0 to 2) a refused move would have broken: the one that would get the Gold or Gear face.</summary>
        private int DieToBreak(FaceSpot target)
        {
            if (source.IsSpare)
            {
                return DieOf(target.Index);
            }

            if (target.IsSpare)
            {
                return DieOf(source.Index);
            }

            return tab.FaceAt(source).IsGoldOrGear ? DieOf(target.Index) : DieOf(source.Index);
        }

        private static int DieOf(int face)
        {
            return face / RunRules.DIE_FACES;
        }

        /// <summary>The ghost glides back to the face it was picked up from, then hides (as a refused gear drop snaps back).</summary>
        private void SnapBack()
        {
            VisualElement home = tab.TileOf(source);
            VisualElement element = ghost.Element;
            if (home.panel == null)
            {
                HideGhost();
                return;
            }

            Vector2 size = new Vector2(element.resolvedStyle.width, element.resolvedStyle.height);
            Vector2 start = new Vector2(element.resolvedStyle.left, element.resolvedStyle.top);
            Vector2 end = area.WorldToLocal(home.worldBound.center) - size * 0.5f;
            snapBack = PanelTween.Run(
                element,
                settings.SnapBackSeconds,
                progress =>
                {
                    Vector2 at = Vector2.Lerp(start, end, Easing.OutCubic(progress));
                    element.style.left = at.x;
                    element.style.top = at.y;
                },
                HideGhost);
        }

        /// <summary>Hides the ghost, cutting a glide back short.</summary>
        private void HideGhost()
        {
            snapBack?.Pause();
            snapBack = null;
            ghost.Element.style.display = DisplayStyle.None;
            ghost.Element.style.scale = StyleKeyword.Null;
        }
    }
}
