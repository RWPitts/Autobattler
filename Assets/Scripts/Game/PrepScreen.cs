using Autobattler.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The prep half of the battle screen (Prep.uxml): shows it during prep and hides it for the fight, and wires its
    /// parts together: the top bar, the shop, the bench, the inspector, the drag controls and the toast. It redraws
    /// them all whenever the prep state, the phase or the selection changes.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class PrepScreen : MonoBehaviour
    {
        [SerializeField, Tooltip("The practice loop whose prep state and phase the screen shows.")]
        private PracticeLoop loop;

        [SerializeField, Tooltip("The board view whose units are hidden while one is dragged.")]
        private PrepBoardView boardView;

        [SerializeField, Tooltip("The camera that draws the board, used to find the board's cells on screen.")]
        private Camera worldCamera;

        [SerializeField, Min(0.1f), Tooltip("Real seconds a message about a refused action stays on screen.")]
        private float toastSeconds = 1.6f;

        private VisualElement root;
        private VisualElement selectionMarker;
        private Label hintLabel;
        private BoardPicker board;
        private UnitSelection selection;
        private TopBarView topBar;
        private ShopView shop;
        private BenchView bench;
        private UnitInspector inspector;
        private UnitDragger dragger;

        private void Start()
        {
            root = GetComponent<UIDocument>().rootVisualElement.Q("prep-root");
            selectionMarker = root.Q("board-selection");
            hintLabel = root.Q<Label>("hint-label");
            root.Q<Label>("enemy-label").text = GameText.Get("board.enemy");
            root.Q<Label>("yours-label").text = GameText.Get("board.yours");

            var toast = new Toast(root.Q<Label>("toast"), toastSeconds);
            var commands = new PrepCommands(loop.State, toast);
            selection = new UnitSelection();
            board = new BoardPicker(root, worldCamera);
            topBar = new TopBarView(root, loop);
            shop = new ShopView(root, loop, commands);
            bench = new BenchView(root, loop, selection);
            inspector = new UnitInspector(root, loop, selection, commands);
            dragger = new UnitDragger(root, loop, selection, commands, board, bench, shop, boardView);

            loop.State.OnChanged += HandleStateChanged;
            loop.OnPhaseChanged += HandlePhaseChanged;
            selection.OnChanged += Refresh;
            HandlePhaseChanged();
        }

        private void OnDestroy()
        {
            if (loop == null)
            {
                return;
            }

            loop.OnPhaseChanged -= HandlePhaseChanged;
            if (loop.State != null)
            {
                loop.State.OnChanged -= HandleStateChanged;
            }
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

        private void HandlePhaseChanged()
        {
            bool isPrep = loop.Phase == PracticePhase.Prep;
            root.style.display = isPrep ? DisplayStyle.Flex : DisplayStyle.None;
            if (isPrep)
            {
                Refresh();
            }
        }

        private void Refresh()
        {
            topBar.Refresh();
            shop.Refresh();
            bench.Refresh();
            inspector.Refresh();
            RefreshSelectionMarker();
            RefreshHint();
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

        /// <summary>Tells a new player what to do next while the board is empty.</summary>
        private void RefreshHint()
        {
            string key = null;
            if (loop.State.Roster.BoardCount == 0)
            {
                key = HasBenchUnit() ? "hint.place_unit" : "hint.buy_unit";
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
