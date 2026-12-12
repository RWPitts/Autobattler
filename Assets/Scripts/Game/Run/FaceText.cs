using Autobattler.Run;

namespace Autobattler
{
    /// <summary>
    /// The names and lines of Recruit die faces. A Class face is named by its class, a Gilded face "Gilded" and its
    /// class, and the other kinds by their kind alone.
    /// </summary>
    public static class FaceText
    {
        /// <summary>A face on the tray, as its tile or die shows it.</summary>
        public static string NameOf(DieFace face)
        {
            switch (face.Kind)
            {
                case FaceKind.Class:
                    return ClassText.NameOf(face.Class);
                case FaceKind.Gilded:
                    return GameText.Format("dice.face.gilded.name", ClassText.NameOf(face.Class));
                default:
                    return KindName(face.Kind);
            }
        }

        /// <summary>A kind of special face with no class yet, as a face card names it.</summary>
        public static string KindName(FaceKind kind)
        {
            return GameText.Get(kind == FaceKind.Gilded ? "dice.face.gilded.kind" : KeyOf(kind) + ".name");
        }

        /// <summary>What a kind of special face does, with the run's numbers (<paramref name="bonuses"/> may be null for the base ones).</summary>
        public static string LineOf(FaceKind kind, RunBonuses bonuses)
        {
            switch (kind)
            {
                case FaceKind.Gold:
                    int gold = bonuses?.GoldFaceGold ?? RunRules.GOLD_FACE_GOLD;
                    return GameText.Format("dice.face.gold.line", gold, gold + RunRules.GOLD_FACE_COMBO_GOLD);
                case FaceKind.Gear:
                    return GameText.Format("dice.face.gear.line", RunRules.GEAR_PICK_PIECES);
                case FaceKind.Gilded:
                    return GameText.Format("dice.face.gilded.line", RunRules.GILDED_BONUS_LEVELS, RunRules.GILDED_BONUS_LEVELS * RunRules.TRAINING_BONUS_PERCENT_PER_LEVEL);
                case FaceKind.Training:
                case FaceKind.BigTraining:
                    int trainXp = bonuses?.TrainXp ?? RunRules.TRAIN_XP;
                    int xp = RunRules.TrainingFaceXp(trainXp, kind == FaceKind.BigTraining, false, RunRules.CURRENT_ACT);
                    return GameText.Format(KeyOf(kind) + ".line", xp);
                default:
                    return GameText.Get(KeyOf(kind) + ".line");
            }
        }

        private static string KeyOf(FaceKind kind)
        {
            return "dice.face." + kind.ToString().ToLowerInvariant();
        }
    }
}
