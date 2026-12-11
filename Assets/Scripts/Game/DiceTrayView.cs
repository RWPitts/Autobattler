using System;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The Recruit dice, in the prep row: 3 dice showing the unit each landed on (click one to claim it, hover one to
    /// inspect it), or a Gold face's coin pile and gold, a Gear face's crate or a Training face's scroll (dragged onto a
    /// unit by the <see cref="TrainingDieDragger"/>; a click only says so); a Gilded die has a gold frame and a Wild
    /// or Echo die a small badge over its unit. A Hold toggle sits under each die, pips for the rolls left, Rethrow and
    /// Pass. Dice of a pair or a triple are marked. It also plays the tray's own motions: each die tumbling in, a pip
    /// going out, and a nudge when Fight would waste rolls. While a throw is shown (<see cref="BeginShow"/> to
    /// <see cref="EndShow"/>) the dice keep the units they showed before a triple raised them and no combo is marked,
    /// and a press on the prep screen asks for the show to settle instead of acting on the tray.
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
        private readonly Action[] landings = new Action[RunRules.DICE_COUNT];
        private readonly bool[] showsBase = new bool[RunRules.DICE_COUNT];
        private readonly VisualElement rolls;
        private readonly Label rollsLabel;
        private readonly VisualElement[] pips = new VisualElement[MAX_PIPS];
        private readonly Button rethrowButton;
        private readonly Label rethrowPrice;
        private readonly Button passButton;
        private int pipCount;
        private float inputOpensAt;
        private bool isShowing;
        private bool areCombosShown = true;

        public DiceTrayView(VisualElement root, BattleFlow loop, PrepCommands commands, DiceFeedbackSettings settings)
        {
            this.loop = loop;
            this.settings = settings;
            tray = root.Q("dice-tray");
            root.RegisterCallback<PointerDownEvent>(HandlePressDuringShow, TrickleDown.TrickleDown);

            for (int i = 0; i < faces.Length; i++)
            {
                int die = i;
                faces[i] = new Face(tray.Q<Button>("die-" + i));
                faces[i].Button.clicked += () => WhenInputOpen(() => commands.Claim(die));
                faces[i].Button.RegisterCallback<PointerEnterEvent>(evt => OnFaceHovered?.Invoke(die));
                faces[i].Button.RegisterCallback<PointerLeaveEvent>(evt => OnFaceHovered?.Invoke(-1));
                lockButtons[i] = tray.Q<Button>("die-lock-" + i);
                lockButtons[i].text = GameText.Get("dice.hold");
                lockButtons[i].tooltip = GameText.Get("tutorial.hold_tip");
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
            rethrowButton.tooltip = GameText.Get("tutorial.hold_tip");
            rethrowButton.Q<Label>("rethrow-title").text = GameText.Get("dice.rethrow");
            rethrowPrice = rethrowButton.Q<Label>("rethrow-price");
            rethrowButton.clicked += () => WhenInputOpen(() => commands.Rethrow());

            passButton = tray.Q<Button>("pass-button");
            passButton.Q<Label>("pass-title").text = GameText.Get("dice.pass");
            passButton.clicked += () => WhenInputOpen(() => commands.Pass());

            root.Q("fight-button").RegisterCallback<PointerEnterEvent>(evt => NudgeIfRollsLeft());
        }

        /// <summary>Raised with the die the pointer is over, and with -1 when it leaves a die.</summary>
        public event Action<int> OnFaceHovered;

        /// <summary>Raised when the player presses anywhere on the prep screen while a throw is shown: the show should land at once.</summary>
        public event Action OnSettleRequested;

        public VisualElement RethrowButton => rethrowButton;

        /// <summary>Whether the tray acts on the player's input now: no throw is being shown and the moment after one has passed.</summary>
        public bool IsInputOpen => !isShowing && Time.realtimeSinceStartup >= inputOpensAt;

        /// <summary>The die (0 to 2) an element belongs to, or -1 when it is not part of a die.</summary>
        public int DieOf(VisualElement element)
        {
            for (int i = 0; i < faces.Length; i++)
            {
                if (element != null && (element == faces[i].Button || faces[i].Button.Contains(element)))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>The rolls-left pips and their line, which shake when a dice action is refused for lack of rolls.</summary>
        public VisualElement RollsElement => rolls;

        /// <summary>The whole tray: dice, pips, Rethrow and Pass.</summary>
        public VisualElement TrayElement => tray;

        /// <summary>Where a die is on the panel.</summary>
        public Rect DieRect(int die)
        {
            return faces[die].Button.worldBound;
        }

        /// <summary>Where a die's picture (its unit, coin pile, crate or scroll) is on the panel.</summary>
        public Rect IconRect(int die)
        {
            return faces[die].Icon.worldBound;
        }

        /// <summary>The Wild star or Echo ring badge of a die (0 to 2).</summary>
        public VisualElement BadgeElement(int die)
        {
            return faces[die].Badge;
        }

        /// <summary>A die (0 to 2) itself, for motions of its own.</summary>
        public VisualElement DieElement(int die)
        {
            return faces[die].Button;
        }

        /// <summary>The Hold tag under a die (0 to 2).</summary>
        public VisualElement LockButton(int die)
        {
            return lockButtons[die];
        }

        /// <summary>The unit a die (0 to 2) shows right now: during a triple's show, the unit before it was raised.</summary>
        public CatalogEntry ShownCardAt(int die)
        {
            DiceTray dice = loop.State.Dice;
            return showsBase[die] ? dice.BaseCardAt(die) : dice.CardAt(die);
        }

        /// <summary>A throw starts to be shown: the dice show their units before any triple raised them, no combo is marked and the tray takes no click until <see cref="EndShow"/>.</summary>
        public void BeginShow()
        {
            for (int i = 0; i < faces.Length; i++)
            {
                StopTumble(i);
                landings[i] = null;
                showsBase[i] = true;
            }

            isShowing = true;
            areCombosShown = false;
            Refresh();
        }

        /// <summary>The show is over: the tray takes clicks again after a moment, so the click that settled it can't also claim.</summary>
        public void EndShow()
        {
            isShowing = false;
            inputOpensAt = Time.realtimeSinceStartup + settings.InputDelaySeconds;
        }

        /// <summary>A die tumbles in: it grows from nothing while turning <paramref name="degrees"/> back to upright, and <paramref name="landed"/> is called as it lands (or when <see cref="LandAll"/> lands it early).</summary>
        public void Tumble(int die, float delaySeconds, float seconds, float degrees, Action landed)
        {
            StopTumble(die);
            VisualElement element = faces[die].Button;
            element.style.scale = new Scale(Vector3.zero);
            landings[die] = landed;
            tumbles[die] = PanelTween.Run(
                element,
                seconds,
                progress =>
                {
                    element.style.scale = new Scale(Vector3.one * Easing.Pop(progress, settings.TumbleOvershoot));
                    element.style.rotate = new Rotate(new Angle(degrees * (1f - Easing.OutCubic(progress)), AngleUnit.Degree));
                },
                () => Land(die),
                delaySeconds);
        }

        /// <summary>Every die still tumbling lands at once.</summary>
        public void LandAll()
        {
            for (int i = 0; i < faces.Length; i++)
            {
                if (landings[i] != null)
                {
                    StopTumble(i);
                    Land(i);
                }
            }
        }

        /// <summary>The dice of a pair or a triple get their marks.</summary>
        public void ShowCombos()
        {
            areCombosShown = true;
            Refresh();
        }

        /// <summary>A die (0 to 2) shows its unit as the throw left it: one tier higher on a triple.</summary>
        public void ShowRaised(int die)
        {
            showsBase[die] = false;
            ShowFace(die);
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
                ShowFace(i);
                ShowCombo(faces[i].Button, areCombosShown ? dice.ComboAt(i) : DiceCombo.None);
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
            int rethrowCost = state.RethrowCost;
            rethrowPrice.text = rethrowCost == 0 ? GameText.Get("reward.free") : GameText.Format("price.format", rethrowCost);
            rethrowButton.EnableInClassList(OFF_CLASS, !hasRolls || state.Gold < rethrowCost);
            passButton.EnableInClassList(OFF_CLASS, !hasRolls);
        }

        /// <summary>Copies of the units the dice show now, laid over their icons, to animate away once the dice change. A die with no unit gives null.</summary>
        public VisualElement[] CopyFaceIcons(PanelEffects effects)
        {
            var copies = new VisualElement[faces.Length];
            for (int i = 0; i < faces.Length; i++)
            {
                CatalogEntry entry = ShownCardAt(i);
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
            if (isShowing)
            {
                OnSettleRequested?.Invoke();
                return;
            }

            if (IsInputOpen)
            {
                action();
            }
        }

        /// <summary>A press anywhere on prep during a show settles it; a press on the tray itself does nothing more.</summary>
        private void HandlePressDuringShow(PointerDownEvent evt)
        {
            if (!isShowing)
            {
                return;
            }

            OnSettleRequested?.Invoke();
            if (evt.target is VisualElement target && (target == tray || tray.Contains(target)))
            {
                evt.StopPropagation();
            }
        }

        private void StopTumble(int die)
        {
            tumbles[die]?.Pause();
            tumbles[die] = null;
            faces[die].Button.style.scale = StyleKeyword.Null;
            faces[die].Button.style.rotate = StyleKeyword.Null;
        }

        private void Land(int die)
        {
            Action landed = landings[die];
            landings[die] = null;
            tumbles[die] = null;
            faces[die].Button.style.scale = StyleKeyword.Null;
            faces[die].Button.style.rotate = StyleKeyword.Null;
            landed?.Invoke();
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

        /// <summary>The Hold toggle shows only under a die that shows something (a unit, Gold, Gear or Training); it is dimmed when the die can't be held now (a click still says why).</summary>
        private static void ShowLock(Button lockButton, DiceTray dice, int die)
        {
            bool isLocked = dice.IsLocked(die);
            lockButton.EnableInClassList(LOCK_HIDDEN_CLASS, !dice.Shows(die));
            lockButton.EnableInClassList(LOCK_HELD_CLASS, isLocked);
            lockButton.parent.EnableInClassList("die-slot--held", isLocked);
            lockButton.EnableInClassList(LOCK_OFF_CLASS, !isLocked && !dice.CanLock(die));
        }

        /// <summary>Draws what a die (0 to 2) shows: its unit (with a Gilded frame or a Wild or Echo badge), a Gold, Gear or Training face, or nothing.</summary>
        private void ShowFace(int die)
        {
            Face face = faces[die];
            CatalogEntry entry = ShownCardAt(die);
            DiceTray dice = loop.State.Dice;
            DieFace thrown = dice.ThrownFace(die);
            bool isBasic = dice.Shows(die) && !thrown.ShowsUnit;
            face.Button.EnableInClassList(EMPTY_CLASS, entry == null && !isBasic);
            for (int tier = 1; tier <= RunRules.TIERS; tier++)
            {
                face.Button.EnableInClassList(TIER_CLASS + tier, entry != null && entry.Tier == tier);
            }

            ClassBand.Show(face.Button, entry?.Class);
            face.Button.EnableInClassList(FaceLook.GILDED_CLASS, entry != null && thrown.Kind == FaceKind.Gilded);
            FaceLook.ShowArt(face.Badge, entry != null ? thrown.Kind : (FaceKind?)null);
            FaceLook.ShowArt(face.Icon, isBasic ? thrown.Kind : (FaceKind?)null);
            if (isBasic)
            {
                ShowBasicFace(face, die, thrown);
                return;
            }

            if (entry == null)
            {
                face.Name.text = string.Empty;
                return;
            }

            UnitAsset asset = loop.Catalog.Get(entry.Id);
            UnitIcons.ShowShape(face.Icon, asset.PortraitSprite, asset.IconTint(loop.PlayerColor));
            face.Name.text = GameText.Get(entry.Id);
        }

        /// <summary>A Gold face shows its coin pile and the gold it pays (more in a pair or a triple), a Gear or Training face its picture and name.</summary>
        private void ShowBasicFace(Face face, int die, DieFace thrown)
        {
            face.Icon.style.backgroundImage = StyleKeyword.Null;
            face.Icon.style.unityBackgroundImageTintColor = StyleKeyword.Null;
            if (thrown.Kind != FaceKind.Gold)
            {
                face.Name.text = FaceText.NameOf(thrown);
                return;
            }

            bool inCombo = areCombosShown && loop.State.Dice.ComboAt(die) != DiceCombo.None;
            int gold = loop.State.Bonuses.GoldFaceGold + (inCombo ? RunRules.GOLD_FACE_COMBO_GOLD : 0);
            face.Name.text = GameText.Format("dice.face.gold.amount", gold);
        }

        private readonly struct Face
        {
            public Face(Button button)
            {
                Button = button;
                Icon = button.Q("die-icon");
                Name = button.Q<Label>("die-name");
                Badge = button.Q("die-badge");
            }

            public Button Button { get; }
            public VisualElement Icon { get; }
            public Label Name { get; }

            /// <summary>The small star or ring of a Wild or Echo die, over its unit.</summary>
            public VisualElement Badge { get; }
        }
    }
}
