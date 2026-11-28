using System;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The Recruit dice of a Dice run, in the shop row: 3 dice showing the unit each landed on (click one to claim it,
    /// hover one to inspect it), pips for the rolls left, Rethrow and Pass. It hides itself in a Shop run. It also plays
    /// the tray's own motions: the dice tumbling in, a pip going out, and a nudge when Fight would waste rolls.
    /// </summary>
    public sealed class DiceTrayView
    {
        private const string EMPTY_CLASS = "die--empty";
        private const string TIER_CLASS = "die--tier-";
        private const string OFF_CLASS = "unaffordable";
        private const string PIP_CLASS = "die-pip";
        private const string USED_PIP_CLASS = "die-pip--used";
        private const int MAX_PIPS = RunRules.DICE_FIRST_PREP_ROLLS > RunRules.DICE_ROLLS_PER_PREP ? RunRules.DICE_FIRST_PREP_ROLLS : RunRules.DICE_ROLLS_PER_PREP;

        private readonly BattleFlow loop;
        private readonly DiceFeedbackSettings settings;
        private readonly VisualElement tray;
        private readonly Face[] faces = new Face[RunRules.DICE_COUNT];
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
            pipCount = loop.State.Dice?.RollsLeft ?? 0;
        }

        public void Refresh()
        {
            PrepState state = loop.State;
            DiceTray dice = state.Dice;
            tray.style.display = dice != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (dice == null)
            {
                return;
            }

            for (int i = 0; i < faces.Length; i++)
            {
                ShowFace(faces[i], dice.CardAt(i));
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

        /// <summary>The dice that show a unit tumble in one after another, and the tray ignores clicks for a moment so a double click can't claim twice.</summary>
        public void TumbleIn()
        {
            inputOpensAt = Time.realtimeSinceStartup + settings.InputDelaySeconds;
            for (int i = 0; i < faces.Length; i++)
            {
                tumbles[i]?.Pause();
                Button die = faces[i].Button;
                if (die.ClassListContains(EMPTY_CLASS))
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
                CatalogEntry entry = loop.State.Dice?.CardAt(i);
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
            if (loop.Phase == BattlePhase.Prep && loop.State.Dice != null && loop.State.Dice.RollsLeft > 0)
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

        private void ShowFace(Face face, CatalogEntry entry)
        {
            face.Button.EnableInClassList(EMPTY_CLASS, entry == null);
            for (int tier = 1; tier <= RunRules.PRICE_TIERS; tier++)
            {
                face.Button.EnableInClassList(TIER_CLASS + tier, entry != null && entry.Price == tier);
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
