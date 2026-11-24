using System;
using Autobattler.Run;

namespace Autobattler
{
    /// <summary>
    /// The shown name and one-line description of each enemy threat, from Text.csv under <c>threat.dives.name</c>,
    /// <c>threat.dives.line</c> and so on.
    /// </summary>
    public static class ThreatText
    {
        public static string NameKeyOf(EnemyThreat threat)
        {
            return "threat." + Stem(threat) + ".name";
        }

        public static string LineKeyOf(EnemyThreat threat)
        {
            return "threat." + Stem(threat) + ".line";
        }

        public static string NameOf(EnemyThreat threat)
        {
            return GameText.Get(NameKeyOf(threat));
        }

        public static string LineOf(EnemyThreat threat)
        {
            return GameText.Get(LineKeyOf(threat));
        }

        /// <summary>The preview's heading for a threat: "Threat: Dives your back line".</summary>
        public static string TitleOf(EnemyThreat threat)
        {
            return GameText.Format("threat.title", NameOf(threat));
        }

        private static string Stem(EnemyThreat threat)
        {
            switch (threat)
            {
                case EnemyThreat.DivesBackLine:
                    return "dives";
                case EnemyThreat.PunishesBunched:
                    return "bunched";
                case EnemyThreat.Armored:
                    return "armored";
                case EnemyThreat.Warded:
                    return "warded";
                case EnemyThreat.Sustains:
                    return "sustains";
                case EnemyThreat.FlanksEdge:
                    return "flanks";
                default:
                    throw new ArgumentOutOfRangeException(nameof(threat), threat, "Unknown enemy threat.");
            }
        }
    }
}
