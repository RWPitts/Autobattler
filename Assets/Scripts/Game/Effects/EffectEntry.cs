using System;
using UnityEngine;

namespace Autobattler
{
    /// <summary>One visual effect of the <see cref="EffectLibrary"/>: a flipbook of sprites and how it is drawn.</summary>
    [Serializable]
    public sealed class EffectEntry
    {
        [SerializeField, Tooltip("The name units and the battle code use to ask for this effect.")]
        private string name;

        [SerializeField, Tooltip("The picture, one sprite per frame, in play order.")]
        private Sprite[] frames;

        [SerializeField, Min(1f), Tooltip("Frames shown per second at 1x speed.")]
        private float framesPerSecond = 40f;

        [SerializeField, Min(0.01f), Tooltip("How wide one frame is drawn, in cells (a cell is 1 world unit wide). The art fills only part of a frame, so this is bigger than the effect looks.")]
        private float size = 1f;

        [SerializeField, Tooltip("Multiplies the picture's colours; white leaves them as drawn.")]
        private Color tint = Color.white;

        [SerializeField, Tooltip("Where the effect sits from the point it is played at, in cells (x right, y up).")]
        private Vector2 offset;

        [SerializeField, Tooltip("True for an effect that repeats until it is stopped, like a status. False plays once and goes away.")]
        private bool loop;

        [SerializeField, Tooltip("How the picture is turned toward the action. A slash mirrors to the attacker's side; a stab or a bolt points at its target.")]
        private EffectFacing facing;

        [SerializeField, Tooltip("True draws the effect under the unit it sits on, for something at its feet.")]
        private bool behindUnits;

        public string Name => name;
        public Sprite[] Frames => frames;
        public float FramesPerSecond => framesPerSecond;
        public float Size => size;
        public Color Tint => tint;
        public Vector2 Offset => offset;
        public bool Loop => loop;
        public EffectFacing Facing => facing;
        public bool BehindUnits => behindUnits;

        /// <summary>How long one pass through the frames takes at 1x speed.</summary>
        public float Seconds => frames == null || frames.Length == 0 ? 0f : frames.Length / framesPerSecond;
    }
}
