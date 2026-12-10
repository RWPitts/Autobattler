using System;
using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>How the first-target lines look.</summary>
    [Serializable]
    public sealed class TargetLineSettings
    {
        [SerializeField, Range(1f, 16f), Tooltip("Thickness of a target line, in panel pixels.")]
        private float lineWidth = 5f;

        [SerializeField, Range(0f, 1f), Tooltip("How opaque a target line is. The team colour's own alpha is replaced by this.")]
        private float alpha = 0.7f;

        [SerializeField, Min(0f), Tooltip("Length of the arrowhead at the target end of a line, in panel pixels.")]
        private float arrowSize = 24f;

        [SerializeField, Min(0f), Tooltip("Radius of the dot at the start of a line, in panel pixels.")]
        private float dotRadius = 7f;

        [SerializeField, Range(0f, 0.5f), Tooltip("How far a line keeps clear of the middle of the unit it starts at, as a fraction of a cell, so it does not cover the unit.")]
        private float startGap = 0.25f;

        [SerializeField, Range(0f, 0.5f), Tooltip("How far an arrowhead stops short of the middle of its target, as a fraction of a cell.")]
        private float endGap = 0.3f;

        [SerializeField, Min(0f), Tooltip("How far every line is shifted sideways, to the left of the way it points, in pixels. Your lines point up the screen and the enemy's point down, so yours sit left of the middle and the enemy's right, and two lines in one column run side by side.")]
        private float sideOffset = 14f;

        [SerializeField, Min(0f), Tooltip("How much further sideways, in pixels, each extra line of the same direction is moved when it would lie exactly on top of another (two of your units in one column aiming at the same enemy).")]
        private float stackSpread = 18f;

        public float LineWidth => lineWidth;
        public float Alpha => alpha;
        public float ArrowSize => arrowSize;
        public float DotRadius => dotRadius;
        public float StartGap => startGap;
        public float EndGap => endGap;
        public float SideOffset => sideOffset;
        public float StackSpread => stackSpread;
    }

    /// <summary>How the move preview's tinted cells look.</summary>
    [Serializable]
    public sealed class MovePreviewSettings
    {
        [SerializeField, Tooltip("Tint of the cells a move of yours covers. Its alpha is the frame's; the fill uses Fill Alpha.")]
        private Color playerColor = new Color(0.3f, 0.55f, 1f, 0.85f);

        [SerializeField, Tooltip("Tint of the cells an enemy's move covers. Its alpha is the frame's; the fill uses Fill Alpha.")]
        private Color enemyColor = new Color(1f, 0.35f, 0.35f, 0.85f);

        [SerializeField, Range(0f, 1f), Tooltip("How opaque the fill inside a tinted cell is. The team colour's own alpha is replaced by this.")]
        private float fillAlpha = 0.22f;

        public float FillAlpha => fillAlpha;

        public Color ColorOf(Team team)
        {
            return team == Team.TeamA ? playerColor : enemyColor;
        }
    }

    /// <summary>The tuning of what the board shows when a unit is hovered, selected or dragged. It sits on the <see cref="PrepScreen"/> component.</summary>
    [Serializable]
    public sealed class BoardPreviewSettings
    {
        [SerializeField, Tooltip("The lines from a unit to the unit it attacks first.")]
        private TargetLineSettings targetLines = new TargetLineSettings();

        [SerializeField, Tooltip("The tinted cells a hovered or dragged unit's move covers.")]
        private MovePreviewSettings movePreview = new MovePreviewSettings();

        public TargetLineSettings TargetLines => targetLines;
        public MovePreviewSettings MovePreview => movePreview;
    }
}
