using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The juice of the Dice tab's drags (GDD "Spare faces and the Dice tab", Feel), on sight, sound and motion: a
    /// picked-up face lifts and the faces it can go on glow, the one under the pointer lit; a landing squash-pops with a
    /// burst in the face's colour and the lock click, while the face it replaced flies in an arc to where it ends up and
    /// pops in with the gear-off clink; a refused drop shakes the die it would have broken. <see cref="FaceDragger"/>
    /// tells it what happened.
    /// </summary>
    public sealed class DiceTabFeedback
    {
        private const string LIFTED_CLASS = "face--lifted";
        private const string CAN_DROP_CLASS = "face--can-drop";
        private const string DROP_HOVER_CLASS = "face--drop-hover";
        private const string FLYING_CLASS = "face-flying";
        private const string BAND_CLASS = "class-band";
        private const float LAND_PEAK_AT = 0.35f;
        private const float LAND_DIP_AT = 0.7f;

        private readonly MapDiceTab tab;
        private readonly PanelEffects effects;
        private readonly SoundPlayer sounds;
        private readonly DiceTabFeedbackSettings settings;
        private readonly List<VisualElement> glowing = new List<VisualElement>();
        private VisualElement lifted;
        private VisualElement lit;
        private IVisualElementScheduledItem lift;

        public DiceTabFeedback(MapDiceTab tab, PanelEffects effects, SoundPlayer sounds, DiceTabFeedbackSettings settings)
        {
            this.tab = tab;
            this.effects = effects;
            this.sounds = sounds;
            this.settings = settings;
        }

        /// <summary>A face was picked up: its tile lifts and dims where it sits, and the faces in <paramref name="targets"/> (where a drop would be accepted) glow.</summary>
        public void PickedUp(FaceSpot source, IEnumerable<FaceSpot> targets)
        {
            Clear();
            VisualElement tile = tab.TileOf(source);
            lifted = tile;
            tile.AddToClassList(LIFTED_CLASS);
            lift = PanelTween.Run(tile, settings.LiftSeconds, progress => tile.style.scale = new Scale(Vector3.one * Mathf.Lerp(1f, settings.LiftScale, Easing.OutCubic(progress))));
            foreach (FaceSpot target in targets)
            {
                VisualElement glow = tab.TileOf(target);
                glow.AddToClassList(CAN_DROP_CLASS);
                glowing.Add(glow);
            }
        }

        /// <summary>Lights the face under the pointer when a drop there would be accepted (null for none).</summary>
        public void Hovering(FaceSpot? spot)
        {
            VisualElement tile = spot.HasValue ? tab.TileOf(spot.Value) : null;
            if (tile != null && !glowing.Contains(tile))
            {
                tile = null;
            }

            if (tile == lit)
            {
                return;
            }

            lit?.RemoveFromClassList(DROP_HOVER_CLASS);
            lit = tile;
            lit?.AddToClassList(DROP_HOVER_CLASS);
        }

        /// <summary>The drag is over: the lifted tile settles and the glows go out.</summary>
        public void Clear()
        {
            lift?.Pause();
            lift = null;
            if (lifted != null)
            {
                lifted.RemoveFromClassList(LIFTED_CLASS);
                lifted.style.scale = StyleKeyword.Null;
                lifted = null;
            }

            foreach (VisualElement tile in glowing)
            {
                tile.RemoveFromClassList(CAN_DROP_CLASS);
                tile.RemoveFromClassList(DROP_HOVER_CLASS);
            }

            glowing.Clear();
            lit = null;
        }

        /// <summary>The colour of a face's landing burst: the class band drawn on <paramref name="shown"/> (a tile showing it), or the special faces' colour.</summary>
        public Color BurstColorOf(VisualElement shown, DieFace face)
        {
            VisualElement band = shown.Q(className: BAND_CLASS);
            return face.HasClass && band != null ? band.resolvedStyle.backgroundColor : settings.SpecialBurstColor;
        }

        /// <summary>
        /// A drop landed: the <paramref name="landing"/> tile, now showing the moved face, squash-pops with a burst of
        /// <paramref name="color"/> and the lock click, and the <paramref name="replaced"/> face flies from there to
        /// <paramref name="home"/>, which waits empty until it pops in with the gear-off clink. The rects are taken
        /// before the run redrew the tab.
        /// </summary>
        public void Landed(FaceSpot landing, Rect landingRect, Color color, FaceSpot home, Rect homeRect, DieFace replaced)
        {
            sounds.Play(SoundCue.LockClick);
            SquashPop(tab.TileOf(landing));
            FlyHome(replaced, landingRect, tab.TileOf(home), homeRect.center);
            effects.Burst(landingRect.center, color, settings.BurstCount, settings.BurstSpeed, settings.BurstSize, settings.BurstSeconds);
        }

        /// <summary>A drop was refused: the net of the die it would have broken (0 to 2) shakes.</summary>
        public void Refused(int die)
        {
            PanelMotion.Shake(tab.NetOf(die), settings.ShakeSeconds, settings.ShakePixels);
        }

        private void SquashPop(VisualElement tile)
        {
            PanelTween.Run(
                tile,
                settings.LandSeconds,
                progress => tile.style.scale = new Scale(Vector3.one * LandScale(progress)),
                () => tile.style.scale = StyleKeyword.Null);
        }

        /// <summary>The landing tile's size over its squash-pop: up to the peak, down to the dip, back to full size.</summary>
        private float LandScale(float progress)
        {
            if (progress < LAND_PEAK_AT)
            {
                return Mathf.Lerp(1f, settings.LandPeakScale, Easing.OutCubic(progress / LAND_PEAK_AT));
            }

            if (progress < LAND_DIP_AT)
            {
                return Mathf.Lerp(settings.LandPeakScale, settings.LandDipScale, (progress - LAND_PEAK_AT) / (LAND_DIP_AT - LAND_PEAK_AT));
            }

            return Mathf.Lerp(settings.LandDipScale, 1f, Easing.OutCubic((progress - LAND_DIP_AT) / (1f - LAND_DIP_AT)));
        }

        /// <summary>A copy of the face's tile flies from <paramref name="from"/> to <paramref name="to"/> on an upward arc; the home tile stays hidden until it lands.</summary>
        private void FlyHome(DieFace face, Rect from, VisualElement home, Vector2 to)
        {
            var copy = new FaceTile(new VisualElement());
            copy.Show(face);
            VisualElement flying = copy.Element;
            flying.AddToClassList(FLYING_CLASS);
            effects.Adopt(flying);
            flying.style.width = from.width;
            flying.style.height = from.height;
            flying.style.left = from.x;
            flying.style.top = from.y;
            home.style.opacity = 0f;
            PanelTween.Run(
                flying,
                settings.FlightSeconds,
                progress =>
                {
                    float eased = Mathf.SmoothStep(0f, 1f, progress);
                    Vector2 center = Vector2.Lerp(from.center, to, eased) + new Vector2(0f, -settings.FlightArcPixels * Mathf.Sin(progress * Mathf.PI));
                    flying.style.left = center.x - from.width * 0.5f;
                    flying.style.top = center.y - from.height * 0.5f;
                },
                () =>
                {
                    effects.Discard(flying);
                    home.style.opacity = StyleKeyword.Null;
                    sounds.Play(SoundCue.GearUnequip);
                    PanelMotion.Pop(home, settings.ArrivePopSeconds, settings.ArrivePopOvershoot);
                });
        }
    }
}
