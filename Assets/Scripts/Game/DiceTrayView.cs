using System;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The Recruit dice, in the prep row: 3 dice showing the unit each landed on (click one to claim it, hover one to
    /// inspect it), a Hold toggle under each die, pips for the rolls left, Rethrow and Pass. Dice of a pair or a triple
    /// are marked. It also plays the tray's own motions: the dice tumbling in, a pip going out, and a nudge when Fight
    /// would waste rolls.
    /// </summary>
    public sealed class DiceTrayView
    {
        private const string EMPTY_CLASS = "die--empty";
        private const string TIER_CLASS = "die--tier-";
        private const string OFF_CLASS = "unaffordable";
        private const string PAIR_CLASS = "die--pair";
        private const string TRIPLE_CLASS = "die--triple";
        private const string LOCK_HELD_CLASS = "die-lock--held";
        private const string LOCK_OFF_CLASS = "die-lock--off";
        private const string LOCK_HIDDEN_CLASS = "die-lock--hidden";
        private const string PIP_CLASS = "die-pip";
        private const string USED_PIP_CLASS = "die-pip--used";
        private const int MAX_PIPS = RunRules.DICE_FIRST_PREP_ROLLS > RunRules.DICE_ROLLS_PER_PREP ? RunRules.DICE_FIRST_PREP_ROLLS : RunRules.DICE_ROLLS_PER_PREP;

        private readonly BattleFlow loop;
        private readonly DiceFeedbackSettings settings;
        private readonly VisualElement tray;
        private readonly Face[] faces = new Face[RunRules.DICE_COUNT];
        private readonly Button[] lockButtons = new Button[RunRules.DICE_COUNT];
        private readonly IVisualElementScheduledItem[] tumbles = new IVisualElementScheduledItem[RunRules.DICE_COUNT];
        private readonly VisualElement rolls;
        private readonly Label rollsLabel;
        private readonly VisualElement[] pips = new VisualElement[MAX_PIPS];
        private readonly Button rethrowButton;
        private readonly Button passButton;
        private int pipCount;
        private float inputOpensAt;

        public DiceTrayView(VisualElement root, BattleFlow loop, PrepCommands commands, DiceFeedbackSettings settings)
        {
            this.loop = loop;
            this.settings = settings;
            tray = root.Q("dice-tray");

            for (int i = 0; i < faces.Length; i++)
            {
                int die = i;
                faces[i] = new Face(tray.Q<Button>("die-" + i));
                faces[i].Button.clicked += () => WhenInputOpen(() => commands.Claim(die));
                faces[i].Button.RegisterCallback<PointerEnterEvent>(evt => OnFaceHovered?.Invoke(die));
                faces[i].Button.RegisterCallback<PointerLeaveEvent>(evt => OnFaceHovered?.Invoke(-1));
                lockButtons[i] = tray.Q<Button>("die-lock-" + i);
                lockButtons[i].text = GameText.Get("dice.hold");
                lockButtons[i].clicked += () => WhenInputOpen(() => commands.ToggleLock(die));
            }

            rolls = tray.Q("dice-rolls");
            rollsLabel = rolls.Q<Label>("dice-rolls-label");
            VisualElement pipRow = rolls.Q("dice-pips");
            for (int i = 0; i < pips.Length; i++)
            {
                pips[i] = new VisualElement { pickingMode = PickingMode.Ignore };
                pips[i].AddToClassList(PIP_CLASS);
                pipRow.Add(pips[i]);
            }

            rethrowButton = tray.Q<Button>("rethrow-button");
            rethrowButton.Q<Label>("rethrow-title").text = GameText.Get("dice.rethrow");
            rethrowButton.Q<Label>("rethrow-price").text = GameText.Format("price.format", RunRules.RETHROW_COST);
            rethrowButton.clicked += () => WhenInputOpen(() => commands.Rethrow());

            passButton = tray.Q<Button>("pass-button");
            passButton.Q<Label>("pass-title").text = GameText.Get("dice.pass");
            passButton.clicked += () => WhenInputOpen(() => commands.Pass());

            root.Q("fight-button").RegisterCallback<PointerEnterEvent>(evt => NudgeIfRollsLeft());
        }

        /// <summary>Raised with the die the pointer is over, and with -1 when it leaves a die.</summary>
        public event Action<int> OnFaceHovered;

        public VisualElement RethrowButton => rethrowButton;

        /// <summary>The rolls-left pips and their line, which shake when a dice action is refused for lack of rolls.</summary>
        public VisualElement RollsElement => rolls;

        /// <summary>Where a die is on the panel.</summary>
        public Rect DieRect(int die)
        {
            return faces[die].Button.worldBound;
        }

        /// <summary>A new prep is showing: the pips count its rolls from here.</summary>
        public void StartPrep()
        {
            pipCount = loop.State.Dice.RollsLeft;
        }

        public void Refresh()
        {
            PrepState state = loop.State;
            DiceTray dice = state.Dice;

            for (int i = 0; i < faces.Length; i++)
            {
                ShowFace(faces[i], dice.CardAt(i));
                ShowCombo(faces[i].Button, dice.ComboAt(i));
                ShowLock(lockButtons[i], dice, i);
            }

            pipCount = Math.Max(pipCount, dice.RollsLeft);
            for (int i = 0; i < pips.Length; i++)
            {
                pips[i].style.display = i < pipCount ? DisplayStyle.Flex : DisplayStyle.None;
                pips[i].EnableInClassList(USED_PIP_CLASS, i >= dice.RollsLeft);
            }

            rollsLabel.text = RollsText(dice.RollsLeft);
            bool hasRolls = dice.RollsLeft > 0;
            rethrowButton.EnableInClassList(OFF_CLASS, !hasRolls || state.Gold < RunRules.RETHROW_COST);
            passButton.EnableInClassList(OFF_CLASS, !hasRolls);
        }

        /// <summary>The dice that show a new unit (not the held ones) tumble in one after another, and the tray ignores clicks for a moment so a double click can't claim twice.</summary>
        public void TumbleIn()
        {
            inputOpensAt = Time.realtimeSinceStartup + settings.InputDelaySeconds;
            for (int i = 0; i < faces.Length; i++)
            {
                tumbles[i]?.Pause();
                Button die = faces[i].Button;
                if (die.ClassListContains(EMPTY_CLASS) || loop.State.Dice.IsLocked(i))
                {
                    continue;
                }

                die.style.scale = new Scale(Vector3.zero);
                tumbles[i] = PanelTween.Run(
                    die,
                    settings.TumbleSeconds,
                    progress =>
                    {
                        die.style.scale = new Scale(Vector3.one * Easing.Pop(progress, settings.TumbleOvershoot));
                        die.style.rotate = new Rotate(new Angle(settings.TumbleDegrees * (1f - Easing.OutCubic(progress)), AngleUnit.Degree));
                    },
                    () =>
                    {
                        die.style.scale = StyleKeyword.Null;
                        die.style.rotate = StyleKeyword.Null;
                    },
                    i * settings.TumbleStaggerSeconds);
            }
        }

        /// <summary>Copies of the units the dice show now, laid over their icons, to animate away once the dice change. A die with no unit gives null.</summary>
        public VisualElement[] CopyFaceIcons(PanelEffects effects)
        {
            var copies = new VisualElement[faces.Length];
            for (int i = 0; i < faces.Length; i++)
            {
                CatalogEntry entry = loop.State.Dice.CardAt(i);
                if (entry != null)
                {
                    UnitAsset asset = loop.Catalog.Get(entry.Id);
                    copies[i] = effects.Ghost(faces[i].Icon.worldBound, asset.PortraitSprite, asset.IconTint(loop.PlayerColor));
                }
            }

            return copies;
        }

        /// <summary>The pip of the roll just used swells as it goes out.</summary>
        public void PulsePip(int index)
        {
            if (index >= 0 && index < pips.Length)
            {
                PanelMotion.Pulse(pips[index], settings.PipPulseSeconds, settings.PipPulseScale);
            }
        }

        private void NudgeIfRollsLeft()
        {
            if (loop.Phase == BattlePhase.Prep && loop.State.Dice.RollsLeft > 0)
            {
                PanelMotion.Pulse(rolls, settings.NudgeSeconds, settings.NudgeScale);
            }
        }

        private void WhenInputOpen(Action action)
        {
            if (Time.realtimeSinceStartup >= inputOpensAt)
            {
                action();
            }
        }

        private string RollsText(int rollsLeft)
        {
            if (rollsLeft > 1)
            {
                return GameText.Format("dice.rolls_left", rollsLeft);
            }

            if (rollsLeft == 1)
            {
                return GameText.Get("dice.rolls_left_one");
            }

            return GameText.Get(IsBossRetry() ? "dice.no_rolls_retry" : "dice.rolls_used");
        }

        /// <summary>A boss retry's prep gets no rolls, so it had none from the start.</summary>
        private bool IsBossRetry()
        {
            return pipCount == 0 && loop.Run?.CurrentStop?.Type == StopType.Boss;
        }

        private static void ShowCombo(Button die, DiceCombo combo)
        {
            die.EnableInClassList(PAIR_CLASS, combo == DiceCombo.Pair);
            die.EnableInClassList(TRIPLE_CLASS, combo == DiceCombo.Triple);
        }

        /// <summary>The Hold toggle shows only under a die with a unit; it is dimmed when the die can't be held now (a click still says why).</summary>
        private static void ShowLock(Button lockButton, DiceTray dice, int die)
        {
            bool isLocked = dice.IsLocked(die);
            lockButton.EnableInClassList(LOCK_HIDDEN_CLASS, dice.CardAt(die) == null);
            lockButton.EnableInClassList(LOCK_HELD_CLASS, isLocked);
            lockButton.EnableInClassList(LOCK_OFF_CLASS, !isLocked && !dice.CanLock(die));
        }

        private void ShowFace(Face face, CatalogEntry entry)
        {
            face.Button.EnableInClassList(EMPTY_CLASS, entry == null);
            for (int tier = 1; tier <= RunRules.TIERS; tier++)
            {
                face.Button.EnableInClassList(TIER_CLASS + tier, entry != null && entry.Tier == tier);
            }

            ClassBand.Show(face.Button, entry?.Class);
            if (entry == null)
            {
                face.Name.text = string.Empty;
                return;
            }

            UnitAsset asset = loop.Catalog.Get(entry.Id);
            UnitIcons.ShowShape(face.Icon, asset.PortraitSprite, asset.IconTint(loop.PlayerColor));
            face.Name.text = GameText.Get(entry.Id);
        }

        private readonly struct Face
        {
            public Face(Button button)
            {
                Button = button;
                Icon = button.Q("die-icon");
                Name = button.Q<Label>("die-name");
            }

            public Button Button { get; }
            public VisualElement Icon { get; }
            public Label Name { get; }
        }
    }
}
