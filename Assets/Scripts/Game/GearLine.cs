using Autobattler.Run;

namespace Autobattler
{
    /// <summary>
    /// One line of what a piece of gear does, why it does nothing on its wearer (<see cref="GearNoEffect.None"/> when it works),
    /// and whether it can fire only once a fight on its wearer.
    /// </summary>
    public readonly struct GearLine
    {
        public GearLine(string text, GearNoEffect noEffect, bool isOnceAFight = false)
        {
            Text = text;
            NoEffect = noEffect;
            IsOnceAFight = isOnceAFight;
        }

        public string Text { get; }
        public GearNoEffect NoEffect { get; }

        /// <summary>A "move fires" piece on a wearer whose move acts at most once a fight: the line shows the "Once a fight" tag.</summary>
        public bool IsOnceAFight { get; }

        public bool HasEffect => NoEffect == GearNoEffect.None;
    }
}
