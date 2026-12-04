using Autobattler.Run;

namespace Autobattler
{
    /// <summary>One line of what a piece of gear does, and why it does nothing on its wearer (<see cref="GearNoEffect.None"/> when it works).</summary>
    public readonly struct GearLine
    {
        public GearLine(string text, GearNoEffect noEffect)
        {
            Text = text;
            NoEffect = noEffect;
        }

        public string Text { get; }
        public GearNoEffect NoEffect { get; }
        public bool HasEffect => NoEffect == GearNoEffect.None;
    }
}
