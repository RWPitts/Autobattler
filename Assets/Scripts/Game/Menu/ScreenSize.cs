using System;

namespace Autobattler
{
    /// <summary>A screen or window size in pixels. The refresh rate is left out on purpose: the resolution list shows one entry per size.</summary>
    public readonly struct ScreenSize : IEquatable<ScreenSize>
    {
        public ScreenSize(int width, int height)
        {
            Width = width;
            Height = height;
        }

        public int Width { get; }
        public int Height { get; }

        /// <summary>True for a size that can be set: both sides are above zero.</summary>
        public bool IsValid => Width > 0 && Height > 0;

        public bool Equals(ScreenSize other)
        {
            return Width == other.Width && Height == other.Height;
        }

        public override bool Equals(object obj)
        {
            return obj is ScreenSize other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Width * 31 + Height;
        }
    }
}
