using Autobattler.Run;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The run's hub scene: the start screen, the map and the panels of the stops that are not fights (event, merchant, camp,
    /// elite reward), and the end screens. It shows the screen the run's <see cref="RunPhase"/> asks for each time the run
    /// changes, and sends the player to the Battle scene for a fight. It never decides anything: every action is a call to the
    /// <see cref="RunState"/>, and what the player sees is a picture of the answer.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MapScene : MonoBehaviour, IGameMenuHost
    {
        private const string PANEL_OPEN_CLASS = "map--panel-open";

        [Header("Content")]
        [SerializeField, Tooltip("The units, enemy groups and events of the Act.")]
        private RunContentAsset content;

        [SerializeField, Tooltip("Seed of a New Run. 0 picks a new random seed each time (the seed is logged); set one to replay the same Act.")]
        private int newRunSeed;

        [Header("Scene references")]
        [SerializeField, Tooltip("Plays the run screens' sounds.")]
        private SoundPlayer sounds;

        [SerializeField, Tooltip("The effect library the screen's flipbook effects come from.")]
        private EffectLibrary effectLibrary;

        [SerializeField, Tooltip("The pause menu and the options, which this scene hosts (Esc, and the start screen's Options button).")]
        private GameMenus menus;

        [Header("Tuning")]
        [SerializeField, Min(0.1f), Tooltip("Real seconds a message about a refused action stays on screen.")]
        private float toastSeconds = 1.8f;

        [SerializeField, Tooltip("The map's road looks, its stops' pulse, the arrival at a stop, and the unit colours.")]
        private MapSettings map = new MapSettings();

        [SerializeField, Tooltip("Where the map's stops stand on its 1920x1080 canvas: the start point, the floors' columns, the band their stops spread over, the nudge of each stop, the boss and how much the roads bend.")]
        private MapLayoutSettings mapLayout = new MapLayoutSettings();

        [SerializeField, Tooltip("The hearts counter of the top bar: how it dips when hearts are spent and swells when they come back.")]
        private HeartsFeedbackSettings hearts = new HeartsFeedbackSettings();

        [SerializeField, Tooltip("The gold counter of the top bar.")]
        private GoldCounterSettings gold = new GoldCounterSettings();

        [SerializeField, Tooltip("What the stop panels play when the player acts.")]
        private StopFeedbackSettings stopFeedback = new StopFeedbackSettings();

        [SerializeField, Tooltip("The banner and the particles of a win or a loss.")]
        private EndFeedbackSettings endFeedback = new EndFeedbackSettings();

        [SerializeField, Tooltip("The party's views on the map (unit list, bench, Armory): their drop marks and the gear, training and release effects.")]
        private MapPartySettings party = new MapPartySettings();

        private RunSession session;
        private RunState run;
        private VisualElement root;
        private VisualElement mapScreen;
        private Label hintMain;
        private Label hintSub;
        private StartScreen startScreen;
        private EnemyPreview preview;
        private MapView mapView;
        private RunTopBar topBar;
        private EventPanel eventPanel;
        private CampPanel campPanel;
        private OfferPanel offerPanel;
        private BlacksmithPanel blacksmithPanel;
        private GildPicker gildPicker;
        private FaceClassPanel classPanel;
        private LeaderPanel leaderPanel;
        private BoonPanel boonPanel;
        private EndScreen endScreen;
        private MapPartyPanel partyPanel;
        private PartyTabs partyTabs;
        private MapDiceTab diceTab;
        private readonly NewFacesCount newFaces = new NewFacesCount();
        private bool isArriving;
        private float holdUntil;

        private void Start()
        {
            session = RunSession.Ensure(content);
            VisualElement documentRoot = GetComponent<UIDocument>().rootVisualElement;
            root = documentRoot.Q("run-root");
            mapScreen = root.Q("map-screen");
            hintMain = root.Q<Label>("map-hint-main");
            hintSub = root.Q<Label>("map-hint-sub");

            var effects = new PanelEffects(root.Q("effects-layer"), effectLibrary);
            var toast = new Toast(root.Q<Label>("toast"), toastSeconds);
            var confirm = new ConfirmDialog(root, menus.Layers);
            var feedback = new StopFeedback(effects, sounds, stopFeedback, toast);

            var heartsView = new HeartsView(root.Q("hearts-chip"), hearts, effects);
            topBar = new RunTopBar(root, gold, heartsView);
            startScreen = new StartScreen(root, confirm, StartNewRun, ContinueRun, menus.OpenOptions, menus.QuitGame);
            var placement = new PreviewPlacement(map.PreviewGap, map.PreviewMargin, map.PreviewArrowInset);
            preview = new EnemyPreview(root.Q("boss-card"), root.Q("preview-card"), root.Q("map-view"), content.Groups, map.EnemyColor, placement);
            mapView = new MapView(root.Q("map-canvas"), map, mapLayout, preview, effects, sounds, ChooseStop);
            new MapFitter(root.Q("map-view"), root.Q("map-canvas"));
            BuildLegend(root.Q("legend"));
            eventPanel = new EventPanel(root, toast, feedback, Hold);
            campPanel = new CampPanel(root, feedback, Hold);
            classPanel = new FaceClassPanel(root, feedback, Hold);
            offerPanel = new OfferPanel(root, toast, feedback, Hold, map.PlayerColor, new GearPictures(content.Gear, content.BuildGear()), classPanel);
            blacksmithPanel = new BlacksmithPanel(root, toast, feedback, map.PlayerColor, OpenGild);
            gildPicker = new GildPicker(root, toast, feedback, Hold);
            leaderPanel = new LeaderPanel(root, feedback, Hold, map.PlayerColor, topBar.Picks);
            boonPanel = new BoonPanel(root, feedback, Hold, topBar.Picks);
            endScreen = new EndScreen(root, effects, sounds, endFeedback, BackToStart);
            partyPanel = new MapPartyPanel(documentRoot, mapScreen, () => run, CanChangeParty, content, map.PlayerColor, toast, effects, sounds, party);
            diceTab = new MapDiceTab(mapScreen, menus.Layers, () => run, toast, sounds, effects, new HoverBox(root.Q("picks-hover")), party.DiceTab);
            diceTab.OnClosed += HandleDiceTabClosed;
            partyTabs = new PartyTabs(mapScreen, diceTab.Close, OpenDiceTab, sounds, party.DiceTab);

            menus.Attach(this);
            Bind(session.Active);
            Route();
        }

        private void OnDestroy()
        {
            Bind(null);
            partyPanel?.Dispose();
        }

        /// <summary>Follows this run (or none): redraws on its changes, and lays its map out.</summary>
        private void Bind(RunState newRun)
        {
            if (run != null)
            {
                run.OnChanged -= HandleRunChanged;
            }

            run = newRun;
            partyPanel.Bind(run);
            if (run == null)
            {
                return;
            }

            run.OnChanged += HandleRunChanged;
            newFaces.MarkSeen(SpareCount());
            topBar.Bind(run);
            mapView.Build(run);
        }

        private void StartNewRun()
        {
            int seed = newRunSeed != 0 ? newRunSeed : Random.Range(1, int.MaxValue);
            Debug.Log("New run seed: " + seed);
            Bind(session.StartNew(seed, !OpeningTutorialView.IsDone(new PlayerPrefsStorage())));
            Route();
        }

        private void ContinueRun()
        {
            if (!session.TryContinue(out string problem))
            {
                Debug.LogWarning("The saved run could not be loaded: " + problem);
                startScreen.Show(session.CheckSave());
                return;
            }

            Bind(session.Active);
            Route();
        }

        private void BackToStart()
        {
            session.Leave();
            Bind(null);
            Route();
        }

        /// <summary>The party can be changed while the player picks the next stop, and not during the walk to the chosen one.</summary>
        private bool CanChangeParty()
        {
            return IsPartyShown() && !isArriving;
        }

        /// <summary>The party menu shows while the player picks the next stop with no panel over the map.</summary>
        private bool IsPartyShown()
        {
            return run != null && run.Phase == RunPhase.ChooseStop && run.GildedPathLeft == 0;
        }

        /// <summary>The Dice tab: the map dims, the party's strips step aside and no stop can be picked until it closes.</summary>
        private void OpenDiceTab()
        {
            if (diceTab.IsOpen || !CanChangeParty())
            {
                return;
            }

            partyPanel.SetVisible(false);
            preview.Hide();
            mapView.IsInputOpen = false;
            partyTabs.ShowSelected(true);
            newFaces.MarkSeen(SpareCount());
            partyTabs.ShowNewFaces(0);
            diceTab.Open();
        }

        private int SpareCount()
        {
            return run.Prep.Dice.SpareFaces.Count;
        }

        /// <summary>Back to Units &amp; Gear: the party's strips come back and stops can be picked again.</summary>
        private void HandleDiceTabClosed()
        {
            partyTabs.ShowSelected(false);
            mapView.IsInputOpen = !isArriving;
            partyPanel.SetVisible(IsPartyShown());
        }

        bool IGameMenuHost.CanPause => run != null && run.Phase != RunPhase.Over;

        bool IGameMenuHost.HasRun => run != null;

        void IGameMenuHost.PauseChanged(bool isPaused)
        {
            // Nothing on the map runs on a clock that a pause has to stop.
        }

        void IGameMenuHost.AbandonRun()
        {
            Bind(null);
            session.Abandon();
            Route();
        }

        void IGameMenuHost.QuitToStart()
        {
            BackToStart();
        }

        /// <summary>The player picked a stop on the map: move there, play the arrival, then show what the stop is.</summary>
        private void ChooseStop(StopId stop)
        {
            StopId? from = run.Position;
            isArriving = true;
            mapView.IsInputOpen = false;
            if (run.MoveTo(stop) != RunResult.Ok)
            {
                isArriving = false;
                mapView.IsInputOpen = true;
                return;
            }

            mapView.PlayArrival(from, stop, () =>
            {
                isArriving = false;
                mapView.IsInputOpen = true;
                Route();
            });
        }

        private void HandleRunChanged()
        {
            topBar.Refresh(run);
            mapView.Refresh();
            partyPanel.Refresh();
            diceTab.Refresh();
            RequestRoute();
        }

        /// <summary>Makes the next change wait this many seconds before the screen moves on, so the feedback of an action can be seen.</summary>
        private void Hold(float seconds)
        {
            holdUntil = Time.realtimeSinceStartup + seconds;
        }

        private void RequestRoute()
        {
            float wait = holdUntil - Time.realtimeSinceStartup;
            if (wait <= 0f)
            {
                Route();
                return;
            }

            root.schedule.Execute(Route).StartingIn((long)(wait * 1000f) + 1);
        }

        /// <summary>Shows the screen the run's phase asks for.</summary>
        private void Route()
        {
            if (isArriving || Time.realtimeSinceStartup < holdUntil)
            {
                return;
            }

            if (run != null && (run.Phase == RunPhase.Prep || run.Phase == RunPhase.Fallen))
            {
                SceneManager.LoadScene(SceneNames.BATTLE);
                return;
            }

            HideAll();
            if (!IsPartyShown())
            {
                diceTab.Close();
            }

            if (run == null)
            {
                startScreen.Show(session.CheckSave());
                return;
            }

            if (run.Phase == RunPhase.Over)
            {
                endScreen.Show(run);
                return;
            }

            topBar.SetVisible(true);
            mapScreen.style.display = DisplayStyle.Flex;
            bool isPanelOpen = run.Phase != RunPhase.ChooseStop || run.GildedPathLeft > 0;
            mapScreen.EnableInClassList(PANEL_OPEN_CLASS, isPanelOpen);
            partyPanel.SetVisible(!isPanelOpen && !diceTab.IsOpen);
            partyTabs.SetVisible(!isPanelOpen);
            partyTabs.ShowSelected(diceTab.IsOpen);
            partyTabs.ShowNewFaces(newFaces.Of(SpareCount()));
            if (isPanelOpen)
            {
                preview.Hide();
            }

            if (run.Phase == RunPhase.ChooseStop && run.GildedPathLeft > 0)
            {
                classPanel.Show(run, GameText.Format("faces.gilded_path_title", run.GildedPathLeft), run.PickGildedPathClass, null);
                return;
            }

            switch (run.Phase)
            {
                case RunPhase.ChooseStop:
                    hintMain.text = GameText.Get(run.Position.HasValue ? "map.hint.next" : "map.hint.first");
                    hintSub.text = GameText.Get("map.hint.hover");
                    break;
                case RunPhase.Event:
                    eventPanel.Show(run);
                    break;
                case RunPhase.Camp:
                    campPanel.Show(run, content.Units);
                    break;
                case RunPhase.Blacksmith:
                    blacksmithPanel.Show(run, content.Units);
                    break;
                case RunPhase.LeaderPick:
                    leaderPanel.Show(run, content.Units);
                    break;
                case RunPhase.BoonPick:
                    boonPanel.Show(run);
                    break;
                default:
                    offerPanel.Show(run, content.Units);
                    break;
            }
        }

        private void HideAll()
        {
            startScreen.Hide();
            endScreen.Hide();
            eventPanel.Hide();
            campPanel.Hide();
            offerPanel.Hide();
            blacksmithPanel.Hide();
            gildPicker.Hide();
            classPanel.Hide();
            leaderPanel.Hide();
            boonPanel.Hide();
            topBar.SetVisible(false);
            partyPanel.SetVisible(false);
            partyTabs.SetVisible(false);
            mapScreen.style.display = DisplayStyle.None;
            hintMain.text = string.Empty;
            hintSub.text = string.Empty;
        }

        /// <summary>The blacksmith's Gild: the Gild picker takes the panel's place until a face is gilded (the run's change routes back) or Back.</summary>
        private void OpenGild()
        {
            blacksmithPanel.Hide();
            gildPicker.Show(run, CloseGild);
        }

        private void CloseGild()
        {
            gildPicker.Hide();
            RequestRoute();
        }

        /// <summary>The legend of the map: a strip with a tag, then each kind of stop's picture and its name.</summary>
        private static void BuildLegend(VisualElement legend)
        {
            var title = new Label(GameText.Get("map.legend")) { pickingMode = PickingMode.Ignore };
            title.AddToClassList("legend-tag");
            legend.Add(title);
            foreach (StopType type in new[] { StopType.Fight, StopType.Elite, StopType.Event, StopType.Merchant, StopType.Blacksmith, StopType.Camp, StopType.Boss })
            {
                var row = new VisualElement { pickingMode = PickingMode.Ignore };
                row.AddToClassList("legend-item");
                row.AddToClassList(StopKinds.StyleClassOf(type));
                var shape = new VisualElement { pickingMode = PickingMode.Ignore };
                shape.AddToClassList("legend-icon");
                row.Add(shape);
                var name = new Label(StopKinds.NameOf(type)) { pickingMode = PickingMode.Ignore };
                name.AddToClassList("legend-name");
                row.Add(name);
                legend.Add(row);
            }
        }
    }
}
