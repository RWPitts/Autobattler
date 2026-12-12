using Autobattler.Run;
using Autobattler.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The prep half of the battle screen (Prep.uxml): shows it during prep and hides it for the fight, and wires its
    /// parts together: the top bar, the prep row (dice, gear shop, Buy XP), the bench and the Armory, the unit list, the
    /// inspector, the traits panel, the drag controls (units and gear), the toast and the feedback (juice). It redraws them all whenever the prep state, the phase or the selection changes.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class PrepScreen : MonoBehaviour
    {
        [Header("Scene references")]
        [SerializeField, Tooltip("The practice loop whose prep state and phase the screen shows.")]
        private BattleFlow loop;

        [SerializeField, Tooltip("The board view whose units are hidden while one is dragged.")]
        private PrepBoardView boardView;

        [SerializeField, Tooltip("The camera that draws the board, used to find the board's cells on screen.")]
        private Camera worldCamera;

        [SerializeField, Tooltip("Plays the fights, so a click on a unit of the fight can be shown in the inspector.")]
        private BattlePlayback playback;

        [SerializeField, Tooltip("Plays the sounds of the prep feedback.")]
        private SoundPlayer sounds;

        [SerializeField, Tooltip("The effect library the screen's flipbook effects come from.")]
        private EffectLibrary effectLibrary;

        [SerializeField, Tooltip("Shakes the camera on the biggest moments of the prep feedback.")]
        private ScreenShake shake;

        [SerializeField, Tooltip("The pause menu and options: while one is open, clicks on the board are ignored.")]
        private GameMenus menus;

        [SerializeField, Tooltip("The gear catalog whose pictures the gear shop, the Armory and the unit card draw.")]
        private GearCatalogAsset gearArt;

        [Header("Tuning")]
        [SerializeField, Min(0.1f), Tooltip("Real seconds a message about a refused action stays on screen.")]
        private float toastSeconds = 1.6f;

        [SerializeField, Tooltip("The lengths, strengths and colours of every prep effect, grouped by action.")]
        private PrepFeedbackSettings feedbackSettings = new PrepFeedbackSettings();

        [SerializeField, Tooltip("How the first-target lines and the counter glow on the board look.")]
        private BoardPreviewSettings previewSettings = new BoardPreviewSettings();

        [SerializeField, Min(0.1f), Tooltip("Real seconds between the swells of the star badge on a unit with a promotion pick open.")]
        private float badgePulseSeconds = 0.6f;

        private PrepState state;
        private VisualElement root;
        private VisualElement fightCatcher;
        private VisualElement selectionMarker;
        private Label hintLabel;
        private BoardPicker board;
        private UnitSelection selection;
        private TopBarView topBar;
        private ShopView shop;
        private GearShopView gearShop;
        private ArmoryStrip armory;
        private GearTooltip gearTooltip;
        private GearDragger gearDragger;
        private TrainingDieDragger trainingDragger;
        private DiceTrayView diceTray;
        private BenchView bench;
        private UnitListView unitList;
        private InspectionController inspection;
        private UnitDragger dragger;
        private ClickInspector clickInspector;
        private BoardFocus focus;
        private BoardHover hover;
        private TargetLinesView targetLines;
        private MovePreviewView movePreview;
        private TargetsToggle targetsToggle;
        private PrepFeedback feedback;
        private ThreatLine threatLine;
        private PromotionPopup popup;
        private PromotionBadges badges;
        private PromotionTeaching teaching;
        private OpeningTutorialView openingTutorial;
        private DiceComboTips comboTips;
        private TraitsPanel traitsPanel;
        private TraitReach traitReach;
        private FieldForgePopup fieldForge;
        private GearPickPopup gearPick;
        private DieFaceHover dieFaceHover;

        private void Start()
        {
            state = loop.State;
            VisualElement documentRoot = GetComponent<UIDocument>().rootVisualElement;
            root = documentRoot.Q("prep-root");
            fightCatcher = documentRoot.Q("fight-catcher");
            selectionMarker = root.Q("board-selection");
            hintLabel = root.Q<Label>("hint-label");
            root.Q<Label>("enemy-label").text = GameText.Get("board.enemy");
            root.Q<Label>("yours-label").text = GameText.Get("board.yours");
            threatLine = new ThreatLine(root);

            var toast = new Toast(root.Q<Label>("toast"), toastSeconds);
            var commands = new PrepCommands(loop.State, toast);
            selection = new UnitSelection();
            board = new BoardPicker(root, worldCamera);
            focus = new BoardFocus();
            popup = new PromotionPopup(documentRoot, loop, commands);
            badges = new PromotionBadges(root, loop, board, badgePulseSeconds);
            teaching = new PromotionTeaching(new PlayerPrefsStorage());
            comboTips = new DiceComboTips(new PlayerPrefsStorage());
            openingTutorial = new OpeningTutorialView(root, loop, focus, new PlayerPrefsStorage());
            commands.OnComboClaimed += HandleComboClaimed;
            var effects = new PanelEffects(root.Q("effects-layer"), effectLibrary);
            topBar = new TopBarView(root, loop, feedbackSettings.Gold, feedbackSettings.Hearts, effects);
            var party = new PartyContext(() => loop.State, loop.Catalog, loop.PlayerColor, () => loop.Phase == BattlePhase.Prep);
            var gearPictures = new GearPictures(gearArt, state.Gear);
            gearTooltip = new GearTooltip(documentRoot, state.Gear, () => loop.State.Bonuses);
            shop = new ShopView(root, feedbackSettings.Shop);
            gearShop = new GearShopView(root, loop, commands, gearPictures);
            diceTray = new DiceTrayView(root, loop, commands, feedbackSettings.Dice);
            bench = new BenchView(root, party, selection, feedbackSettings.Placement);
            armory = new ArmoryStrip(root, party, gearPictures, gearTooltip);
            unitList = new UnitListView(root, documentRoot.Q("inspector"), party, selection, gearPictures, gearTooltip, feedbackSettings.Placement, badgePulseSeconds);
            var inspector = new UnitInspector(documentRoot, selection, commands, popup.Open, new InspectorGear(documentRoot, party, gearPictures, gearTooltip), new UnitRoadView(documentRoot, badgePulseSeconds));
            inspection = new InspectionController(loop, selection, focus, inspector, diceTray);
            unitList.OnRowHovered += slot => inspection.SetHoveredRow(slot, slot.HasValue ? unitList.RectOf(slot.Value) : default);
            dragger = new UnitDragger(root, loop, selection, commands, board, bench, unitList, shop, boardView, focus, feedbackSettings.Placement);
            var unitTargets = new PrepUnitTargets(party, unitList, bench, board, new DropCursor(root, board, feedbackSettings.Placement));
            gearDragger = new GearDragger(documentRoot, party, selection, commands, unitTargets, shop, armory, gearPictures, gearTooltip, feedbackSettings.Gear);
            trainingDragger = new TrainingDieDragger(documentRoot, loop, diceTray, commands, unitTargets, feedbackSettings.Gear.SnapBackSeconds);
            clickInspector = new ClickInspector(root.panel.visualTree, loop, playback, board, selection, inspection, () => menus.IsOpen || popup.IsOpen || (fieldForge != null && fieldForge.IsOpen) || (gearPick != null && gearPick.IsOpen));
            hover = new BoardHover(root, loop, board, focus);
            targetLines = new TargetLinesView(root, loop, board, focus, previewSettings.TargetLines);
            movePreview = new MovePreviewView(root, loop, board, focus, previewSettings.MovePreview);
            targetsToggle = new TargetsToggle(root, focus);
            traitReach = TraitReach.FromCatalog(loop.Catalog, state.Classes);
            traitsPanel = new TraitsPanel(root, sounds, feedbackSettings.Traits);

            var slotViews = new SlotViews(board, bench, boardView, feedbackSettings.Placement);
            var gearFeedback = new GearFeedback(party, effects, gearPictures, armory, slotViews, unitList, sounds, feedbackSettings.Gear);
            var gearShopFeedback = new GearShopFeedback(gearFeedback, effects, gearShop, shop, sounds, feedbackSettings.Gear);
            feedback = new PrepFeedback(loop, root, effects, topBar, shop, diceTray, bench, slotViews, sounds, shake, feedbackSettings, gearFeedback, gearShopFeedback);
            commands.AttachFeedback(feedback);
            fieldForge = new FieldForgePopup(root, documentRoot, loop, toast, feedback);
            gearPick = new GearPickPopup(documentRoot, loop, gearPictures, gearTooltip, toast, feedback);
            dieFaceHover = new DieFaceHover(loop, diceTray, new HoverBox(root.Q("picks-hover")));

            state.OnChanged += HandleStateChanged;
            state.OnTrained += HandleTrained;
            state.OnPromoted += HandlePromoted;
            loop.OnPhaseChanged += HandlePhaseChanged;
            selection.OnChanged += Refresh;
            focus.OnChanged += HandleFocusChanged;
            inspection.OnChanged += RefreshBoardPreviews;
            HandlePhaseChanged();
        }

        private void OnDestroy()
        {
            // A run's prep state outlives this scene, so it must always be let go of, even when the flow is already gone.
            clickInspector?.Dispose();
            if (state != null)
            {
                state.OnChanged -= HandleStateChanged;
                state.OnTrained -= HandleTrained;
                state.OnPromoted -= HandlePromoted;
                feedback?.Dispose();
            }

            if (loop != null)
            {
                loop.OnPhaseChanged -= HandlePhaseChanged;
            }

            if (focus != null)
            {
                focus.OnChanged -= HandleFocusChanged;
            }
        }

        private void HandleFocusChanged()
        {
            inspection.Refresh();
            boardView.SetHoveredCell(focus.HoveredCell);
        }

        private void HandleStateChanged()
        {
            if (selection.HasSelection && loop.State.Roster.Get(selection.Slot) == null)
            {
                selection.Clear();
                return;
            }

            Refresh();
        }

        /// <summary>Training that opens a promotion pick opens the choice at once.</summary>
        private void HandleTrained(TrainInfo info)
        {
            if (info.UnlocksPick && loop.Phase == BattlePhase.Prep)
            {
                popup.Open(info.Target);
            }
        }

        private void HandlePromoted(Slot slot)
        {
            popup.Close();
        }

        /// <summary>A combo was claimed after the screen redrew for the claim, so its tip is taken down here.</summary>
        private void HandleComboClaimed(DiceCombo combo, bool isTraining)
        {
            comboTips.MarkClaimed(combo, isTraining);
            RefreshHint();
        }

        private void HandlePhaseChanged()
        {
            bool isPrep = loop.Phase == BattlePhase.Prep;
            if (!isPrep)
            {
                openingTutorial.LeavePrep();
                dragger.Cancel();
                popup.Close();
                fieldForge.Close();
                gearPick.Hide();
                gearTooltip.Hide();
                traitsPanel.HideHover();
            }

            root.style.display = isPrep ? DisplayStyle.Flex : DisplayStyle.None;
            fightCatcher.style.display = isPrep ? DisplayStyle.None : DisplayStyle.Flex;
            focus.SetHovered(null);
            inspection.Reset();
            if (isPrep)
            {
                openingTutorial.BeginPrep();
                threatLine.Show(loop.Run?.CurrentGroup?.Kind == GroupKind.Tutorial ? null : loop.Threat);
                diceTray.StartPrep();
                traitsPanel.Forget();
                Refresh();
                feedback.PrepShown();
            }
        }

        private void Refresh()
        {
            topBar.Refresh();
            gearShop.Refresh();
            diceTray.Refresh();
            bench.Refresh();
            armory.Refresh();
            unitList.Refresh();
            dragger.RefreshTrainingTargets();
            inspection.Refresh();
            RefreshSelectionMarker();
            RefreshHint();
            openingTutorial.Refresh();
            badges.Refresh();
            fieldForge.Refresh();
            gearPick.Refresh();
            dieFaceHover.Refresh();
            RefreshTraits();
            TryTeach();
        }

        /// <summary>Redraws the traits panel from the board; a new breakpoint is celebrated only during prep.</summary>
        private void RefreshTraits()
        {
            TeamSetup team = loop.State.BuildTeam(loop.Catalog.DefinitionOf);
            traitsPanel.Refresh(TraitList.Build(team, traitReach), loop.Phase == BattlePhase.Prep);
        }

        /// <summary>Opens the choice by itself the first time ever a unit may pick its branch during prep, so the player learns it exists.</summary>
        private void TryTeach()
        {
            if (loop.Phase != BattlePhase.Prep || popup.IsOpen)
            {
                return;
            }

            Slot? unit = teaching.UnitToTeach(loop.State.Roster);
            if (unit.HasValue)
            {
                popup.Open(unit.Value);
                teaching.MarkDone();
            }
        }

        /// <summary>Redraws what the board shows for the unit pointed at: the first-target lines and the cells its move covers.</summary>
        private void RefreshBoardPreviews()
        {
            targetLines.Refresh();
            movePreview.Refresh();
        }

        private void RefreshSelectionMarker()
        {
            bool onBoard = selection.HasSelection && !selection.Slot.IsBench;
            selectionMarker.style.display = onBoard ? DisplayStyle.Flex : DisplayStyle.None;
            if (!onBoard)
            {
                return;
            }

            Rect rect = board.PanelRectOf(selection.Slot.Cell);
            selectionMarker.style.left = rect.x;
            selectionMarker.style.top = rect.y;
            selectionMarker.style.width = rect.width;
            selectionMarker.style.height = rect.height;
        }

        /// <summary>Explains a pair or a triple on the dice until the player has claimed one, else tells a new player what to do next while the board is empty.</summary>
        private void RefreshHint()
        {
            string key = comboTips.TipKey(loop.State.Dice);
            if (key == null && loop.State.Roster.BoardCount == 0)
            {
                key = HasBenchUnit() ? "hint.place_unit" : "hint.claim_face";
            }

            hintLabel.text = key == null ? string.Empty : GameText.Get(key);
            hintLabel.style.display = key == null ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private bool HasBenchUnit()
        {
            for (int i = 0; i < RunRules.BENCH_SLOTS; i++)
            {
                if (loop.State.Roster.Get(Slot.Bench(i)) != null)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
