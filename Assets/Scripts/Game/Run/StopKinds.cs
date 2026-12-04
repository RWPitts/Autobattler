using System;
using Autobattler.Run;

namespace Autobattler
{
    /// <summary>What the screens call each kind of stop: its style class (the icon and its colour in Run.uss) and its name's text key.</summary>
    public static class StopKinds
    {
        public static string StyleClassOf(StopType type)
        {
            return "stop--" + Suffix(type);
        }

        /// <summary>The style class of a map card's tag chip for this kind of stop (its colour).</summary>
        public static string TagClassOf(StopType type)
        {
            return "card-tag--" + Suffix(type);
        }

        public static string NameKeyOf(StopType type)
        {
            return "stop." + Suffix(type);
        }

        public static string HintKeyOf(StopType type)
        {
            return "stop.hint." + Suffix(type);
        }

        public static string NameOf(StopType type)
        {
            return GameText.Get(NameKeyOf(type));
        }

        private static string Suffix(StopType type)
        {
            switch (type)
            {
                case StopType.Fight:
                    return "fight";
                case StopType.Elite:
                    return "elite";
                case StopType.Merchant:
                    return "merchant";
                case StopType.Event:
                    return "event";
                case StopType.Camp:
                    return "camp";
                case StopType.Boss:
                    return "boss";
                case StopType.Blacksmith:
                    return "blacksmith";
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown stop type.");
            }
        }
    }
}
