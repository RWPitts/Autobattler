using System;
using System.Collections.Generic;
using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The Recruit dice, in the wooden tray on the left of prep: 3 dice showing the unit each landed on (click one to
    /// claim it, hover one to inspect it), or a Gold face's coin pile and gold, a Gear face's crate or a Training
    /// face's scroll (dragged onto a unit by the <see cref="TrainingDieDragger"/>; a click only says so); a Gilded die
    /// has a gold frame and a Wild or Echo die a small badge over its unit. Each die rests on the felt at a spot of a
    /// hand-placed pattern, picked at random per throw (<see cref="DiceRestPattern"/>); held dice keep their spot.
    /// Under the tray sit a Hold tag per die (in its unit's class colour; a held die also shows a lock badge), pips for
    /// the rolls left, Rethrow and Pass. Dice of a pair or a triple are marked. It also plays the tray's own motions:
    /// each die's throw (<see cref="DiceThrowPath"/>), a pip going out, and a nudge when Fight would waste rolls. While a throw is shown (<see
    /// cref="BeginShow"/> to <see cref="EndShow"/>) the dice keep the units they showed before a triple raised them and
    /// no combo is marked, and a press on the prep screen asks for the show to settle instead of acting on the tray.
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
        private const string SLOT_HELD_CLASS = "die-slot--held";
        private const string SLOT_EMPTY_CLASS = "die-slot--empty";
        private const string PIP_CLASS = "die-pip";
        private const string USED_PIP_CLASS = "die-pip--used";
        private const float DIE_SIZE = 140f;
        private const float FELT_WIDTH = 552f;
        private const float FELT_HEIGHT = 424f;
        private const int MAX_PIPS = RunRules.DICE_FIRST_PREP_ROLLS > RunRules.DICE_ROLLS_PER_PREP ? RunRules.DICE_FIRST_PREP_ROLLS : RunRules.DICE_ROLLS_PER_PREP;

        private readonly BattleFlow loop;
        private readonly DiceFeedbackSettings settings;
        private readonly VisualElement tray;
        private readonly VisualElement box;
        private readonly VisualElement felt;
        private readonly Face[] faces = new Face[RunRules.DICE_COUNT];
        private readonly VisualElement[] slots = new VisualElement[RunRules.DICE_COUNT];
        private readonly VisualElement[] shadows = new VisualElement[RunRules.DICE_COUNT];
        private readonly Button[] lockButtons = new Button[RunRules.DICE_COUNT];
        private readonly Vector2[] restCentres = new Vector2[RunRules.DICE_COUNT];
        private readonly IVisualElementScheduledItem[] flights = new IVisualElementScheduledItem[RunRules.DICE_COUNT];
        private readonly Action[] landings = new Action[RunRules.DICE_COUNT];
        private readonly bool[] showsBase = new bool[RunRules.DICE_COUNT];
        private readonly Dictionary<UnitClass, UnitAsset> classPortraits = new Dictionary<UnitClass, UnitAsset>();
        private readonly VisualElement rolls;
        private readonly Label rollsLabel;
        private readonly VisualElement[] pips = new VisualElement[MAX_PIPS];
        private readonly Button rethrowButton;
        private readonly Label rethrowPrice;
        private readonly Button passButton;
        private int pipCount;
        private int restPattern = -1;
        private float inputOpensAt;
        private bool isShowing;
        private bool areCombosShown = true;

        public DiceTrayView(VisualElement root, BattleFlow loop, PrepCommands commands, DiceFeedbackSettings settings)
        {
            this.loop = loop;
            this.settings = settings;
            tray = root.Q("dice-tray");
            box = tray.Q("dice-box");
            felt = tray.Q("dice-felt");
            root.RegisterCallback<PointerDownEvent>(HandlePressDuringShow, TrickleDown.TrickleDown);

            for (int i = 0; i < faces.Length; i++)
            {
                int die = i;
                slots[i] = tray.Q("die-slot-" + i);
                shadows[i] = slots[i].Q("die-shadow");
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
            Scatter(false);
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

        /// <summary>The wooden box and its felt, with the dice in it (not the Hold, Rethrow and Pass row under it): what shakes as dice land.</summary>
        public VisualElement BoxElement => box;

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
                StopFlight(i);
                landings[i] = null;
                showsBase[i] = true;
            }

            isShowing = true;
            areCombosShown = false;
            Scatter(true);
            Refresh();
        }

        /// <summary>The show is over: the tray takes clicks again after a moment, so the click that settled it can't also claim.</summary>
        public void EndShow()
        {
            isShowing = false;
            inputOpensAt = Time.realtimeSinceStartup + settings.InputDelaySeconds;
        }

        /// <summary>
        /// A die is thrown (after <paramref name="delaySeconds"/>): it flies in high from the felt's top-right edge, bounces
        /// off the walls (<paramref name="bounced"/> gets each contact point on the panel), spinning
        /// <paramref name="spinDegrees"/> as it slows, and settles on its rest spot with a small pop. It is drawn bigger the
        /// higher it is, its shadow shrinks, fades and drifts off under it, and its faces flicker by until its last bounce,
        /// when it shows the face it landed on. <paramref name="landed"/> is called as it lands (or when
        /// <see cref="LandAll"/> lands it early).
        /// </summary>
        public void Throw(int die, float delaySeconds, float seconds, float spinDegrees, Action<Vector2> bounced, Action landed)
        {
            StopFlight(die);
            var random = new System.Random(UnityEngine.Random.Range(int.MinValue, int.MaxValue));
            Vector2 feltSize = FeltSize();
            var start = new Vector2(feltSize.x - (float)random.NextDouble() * settings.ThrowStartSpreadPixels, 0f);
            int bounceCount = UnityEngine.Random.Range(settings.MinBounces, settings.MaxBounces + 1);
            var path = new DiceThrowPath(new Rect(Vector2.zero, feltSize), DieSize(die), start, restCentres[die], bounceCount, spinDegrees, random);
            IReadOnlyList<DiceThrowPath.Bounce> bounces = path.Bounces;
            float showsThrownFrom = bounces.Count > 0 ? bounces[bounces.Count - 1].Time : 0f;
            int firstFace = random.Next(RunRules.DIE_FACES);
            int nextBounce = 0;
            int shownStep = -1;

            slots[die].style.visibility = Visibility.Hidden;
            landings[die] = landed;
            flights[die] = PanelTween.Run(
                slots[die],
                seconds,
                progress =>
                {
                    Place(die, path.Sample(progress), LandPop(progress, seconds));
                    for (; nextBounce < bounces.Count && progress >= bounces[nextBounce].Time; nextBounce++)
                    {
                        bounced?.Invoke(felt.LocalToWorld(bounces[nextBounce].Point));
                    }

                    int step = progress < showsThrownFrom ? firstFace + (int)(progress * seconds / settings.FaceCycleSeconds) : int.MaxValue;
                    if (step != shownStep)
                    {
                        shownStep = step;
                        if (step == int.MaxValue)
                        {
                            ShowFace(die);
                        }
                        else
                        {
                            ShowFlyingFace(die, step);
                        }
                    }
                },
                () => Land(die),
                delaySeconds);
        }

        /// <summary>Every die still in the air lands at once.</summary>
        public void LandAll()
        {
            for (int i = 0; i < faces.Length; i++)
            {
                if (landings[i] != null)
                {
                    StopFlight(i);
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
                ShowLock(i);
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

        private void StopFlight(int die)
        {
            flights[die]?.Pause();
            flights[die] = null;
            ClearFlight(die);
        }

        private void Land(int die)
        {
            Action landed = landings[die];
            landings[die] = null;
            flights[die] = null;
            ClearFlight(die);
            ShowFace(die);
            landed?.Invoke();
        }

        /// <summary>Puts a die back on its rest spot as it lies: upright, its own size, its shadow under it.</summary>
        private void ClearFlight(int die)
        {
            slots[die].style.visibility = StyleKeyword.Null;
            slots[die].style.translate = StyleKeyword.Null;
            faces[die].Button.style.scale = StyleKeyword.Null;
            faces[die].Button.style.rotate = StyleKeyword.Null;
            shadows[die].style.translate = StyleKeyword.Null;
            shadows[die].style.scale = StyleKeyword.Null;
            shadows[die].style.opacity = StyleKeyword.Null;
        }

        /// <summary>Draws a flying die where its path has it: moved off its rest spot, turned, bigger the higher it is (plus <paramref name="pop"/>), with its shadow shrunk, faded and drifted off by its height.</summary>
        private void Place(int die, DiceThrowPath.Pose pose, float pop)
        {
            VisualElement slot = slots[die];
            slot.style.visibility = StyleKeyword.Null;
            Vector2 shift = pose.Position - restCentres[die];
            slot.style.translate = new Translate(shift.x, shift.y);

            float height = pose.Height;
            Button element = faces[die].Button;
            element.style.scale = new Scale(Vector3.one * (1f + settings.ThrowHeightScale * height + pop));
            element.style.rotate = new Rotate(new Angle(pose.Rotation, AngleUnit.Degree));

            VisualElement shadow = shadows[die];
            Vector2 drift = settings.ShadowHeightOffset * height;
            shadow.style.translate = new Translate(drift.x, drift.y);
            shadow.style.scale = new Scale(Vector3.one * Mathf.Lerp(1f, settings.ShadowHeightScale, height));
            shadow.style.opacity = Mathf.Lerp(1f, settings.ShadowHeightOpacity, height);
        }

        /// <summary>The swell of a die settling on its spot: it grows past its size and back over the flight's last moment.</summary>
        private float LandPop(float progress, float seconds)
        {
            float window = Mathf.Min(settings.LandPopSeconds / seconds, 1f);
            if (window <= 0f || progress < 1f - window)
            {
                return 0f;
            }

            float settle = (progress - (1f - window)) / window;
            return (settings.TumbleOvershoot - 1f) * Mathf.Sin(settle * Mathf.PI);
        }

        /// <summary>A flying die shows one of its other faces (<paramref name="step"/> counts through them, skipping the one it will land on): the face's band and name, and its picture, or for a Class or Gilded face a unit of its class.</summary>
        private void ShowFlyingFace(int die, int step)
        {
            DiceTray dice = loop.State.Dice;
            int thrown = dice.ThrownFaceAt(die);
            int other = step % (RunRules.DIE_FACES - 1);
            int faceOnDie = other >= thrown ? other + 1 : other;
            DieFace shown = dice.FaceOf(die * RunRules.DIE_FACES + faceOnDie);

            Face face = faces[die];
            face.Button.RemoveFromClassList(EMPTY_CLASS);
            slots[die].RemoveFromClassList(SLOT_EMPTY_CLASS);
            for (int tier = 1; tier <= RunRules.TIERS; tier++)
            {
                face.Button.RemoveFromClassList(TIER_CLASS + tier);
            }

            FaceLook.Show(face.Button, face.Icon, shown);
            FaceLook.ShowArt(face.Badge, null);
            UnitAsset portrait = shown.HasClass ? PortraitOf(shown.Class) : null;
            if (portrait != null)
            {
                UnitIcons.ShowShape(face.Icon, portrait.PortraitSprite, portrait.IconTint(loop.PlayerColor));
            }
            else
            {
                face.Icon.style.backgroundImage = StyleKeyword.Null;
                face.Icon.style.unityBackgroundImageTintColor = StyleKeyword.Null;
            }

            face.Name.text = FaceText.NameOf(shown);
        }

        /// <summary>The unit a class face shows while its die flies: the lowest-tier unit of the class (null when there is none).</summary>
        private UnitAsset PortraitOf(UnitClass unitClass)
        {
            if (!classPortraits.TryGetValue(unitClass, out UnitAsset portrait))
            {
                foreach (UnitAsset unit in loop.Catalog.Units)
                {
                    if (unit.UnitClass == unitClass && (portrait == null || unit.Tier < portrait.Tier))
                    {
                        portrait = unit;
                    }
                }

                classPortraits[unitClass] = portrait;
            }

            return portrait;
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

        /// <summary>The Hold tag shows only for a die that shows something (a unit, Gold, Gear or Training), in its unit's class colour; it is dimmed when the die can't be held now (a click still says why). A held die shows its lock badge.</summary>
        private void ShowLock(int die)
        {
            DiceTray dice = loop.State.Dice;
            Button lockButton = lockButtons[die];
            bool isLocked = dice.IsLocked(die);
            lockButton.EnableInClassList(LOCK_HIDDEN_CLASS, !dice.Shows(die));
            lockButton.EnableInClassList(LOCK_HELD_CLASS, isLocked);
            lockButton.EnableInClassList(LOCK_OFF_CLASS, !isLocked && !dice.CanLock(die));
            ClassBand.Show(lockButton, ShownCardAt(die)?.Class);
            slots[die].EnableInClassList(SLOT_HELD_CLASS, isLocked);
        }

        /// <summary>Lays the dice on the felt at the spots of a pattern picked at random, each a little off its spot and turned. With <paramref name="keepHeld"/>, held dice keep their spot, so the pattern stays while any die is held.</summary>
        private void Scatter(bool keepHeld)
        {
            DiceRestPattern[] patterns = settings.RestPatterns;
            if (patterns == null || patterns.Length == 0)
            {
                return;
            }

            DiceTray dice = loop.State.Dice;
            bool anyHeld = false;
            for (int i = 0; i < slots.Length; i++)
            {
                anyHeld |= dice != null && dice.IsLocked(i);
            }

            bool keepsPattern = keepHeld && anyHeld && restPattern >= 0 && restPattern < patterns.Length;
            if (!keepsPattern)
            {
                restPattern = UnityEngine.Random.Range(0, patterns.Length);
            }

            for (int i = 0; i < slots.Length; i++)
            {
                if (keepsPattern && dice.IsLocked(i))
                {
                    continue;
                }

                Vector2 offset = UnityEngine.Random.insideUnitCircle * settings.RestOffsetPixels;
                Vector2 centre = patterns[restPattern].SpotOf(i) + offset;
                restCentres[i] = centre;
                slots[i].style.left = centre.x - DieSize(i) * 0.5f;
                slots[i].style.top = centre.y - DieSize(i) * 0.5f;
                float tilt = UnityEngine.Random.Range(-settings.RestTiltDegrees, settings.RestTiltDegrees);
                slots[i].style.rotate = new Rotate(new Angle(tilt, AngleUnit.Degree));
            }
        }

        /// <summary>The felt's size, from its layout (or the USS size before the first layout).</summary>
        private Vector2 FeltSize()
        {
            float width = felt.resolvedStyle.width;
            float height = felt.resolvedStyle.height;
            bool isLaidOut = !float.IsNaN(width) && width > 0f && !float.IsNaN(height) && height > 0f;
            return isLaidOut ? new Vector2(width, height) : new Vector2(FELT_WIDTH, FELT_HEIGHT);
        }

        /// <summary>A die's width on the felt, from its laid-out size (or its USS width before the first layout).</summary>
        private float DieSize(int die)
        {
            float width = slots[die].resolvedStyle.width;
            return float.IsNaN(width) || width <= 0f ? DIE_SIZE : width;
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
            slots[die].EnableInClassList(SLOT_EMPTY_CLASS, entry == null && !isBasic);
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
