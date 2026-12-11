using Autobattler.Simulation;
using UnityEngine;

namespace Autobattler
{
    /// <summary>
    /// Pushes the battle camera in on the board while the prep screen's panels are hidden (the fight, its result and the
    /// Fallen step), and eases back to the camera's framing from the scene when prep shows again. The zoomed framing fits
    /// the board to the screen's shape every frame, so a resized window keeps the whole board in view.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class BattleCameraZoom : MonoBehaviour
    {
        [SerializeField, Tooltip("The battle flow whose phase decides the framing.")]
        private BattleFlow loop;

        [SerializeField, Min(0f), Tooltip("World units of space kept left and right of the board's cells while zoomed in.")]
        private float sideMargin = 1f;

        [SerializeField, Min(0f), Tooltip("World units of space kept above and below the board's cells while zoomed in. Units in the top lane stand taller than their cells, so leave room for their heads and bars.")]
        private float verticalMargin = 0.75f;

        [SerializeField, Tooltip("World units the zoomed-in view sits above the board's centre, to give the top lane's units a little more headroom than the bottom lane needs.")]
        private float verticalOffset = 0.25f;

        [SerializeField, Min(0f), Tooltip("Seconds the camera takes to move between the prep and the fight framing.")]
        private float easeSeconds = 0.5f;

        [SerializeField, Tooltip("How the move eases, from the start (0) to the end (1) of its time.")]
        private AnimationCurve ease = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        private Camera battleCamera;
        private float prepSize;
        private Vector3 prepPosition;
        private float startSize;
        private Vector3 startPosition;
        private float easeElapsed;
        private bool isZoomedIn;

        private void Awake()
        {
            battleCamera = GetComponent<Camera>();
            prepSize = battleCamera.orthographicSize;
            prepPosition = transform.position;
        }

        private void Start()
        {
            loop.OnPhaseChanged += HandlePhaseChanged;
            isZoomedIn = loop.Phase != BattlePhase.Prep;
            easeElapsed = easeSeconds;
        }

        private void OnDestroy()
        {
            if (loop != null)
            {
                loop.OnPhaseChanged -= HandlePhaseChanged;
            }
        }

        private void HandlePhaseChanged()
        {
            bool shouldZoomIn = loop.Phase != BattlePhase.Prep;
            if (shouldZoomIn == isZoomedIn)
            {
                return;
            }

            isZoomedIn = shouldZoomIn;
            startSize = battleCamera.orthographicSize;
            startPosition = transform.position;
            easeElapsed = 0f;
        }

        private void LateUpdate()
        {
            float targetSize = isZoomedIn ? FightSize() : prepSize;
            Vector3 targetPosition = isZoomedIn ? FightPosition() : prepPosition;

            if (easeElapsed >= easeSeconds)
            {
                battleCamera.orthographicSize = targetSize;
                transform.position = targetPosition;
                return;
            }

            easeElapsed += Time.unscaledDeltaTime;
            float t = ease.Evaluate(Mathf.Clamp01(easeElapsed / easeSeconds));
            battleCamera.orthographicSize = Mathf.LerpUnclamped(startSize, targetSize, t);
            transform.position = Vector3.LerpUnclamped(startPosition, targetPosition, t);
        }

        /// <summary>The orthographic size that fits the board plus its margins on this screen.</summary>
        private float FightSize()
        {
            float halfHeight = SimulationRules.COLUMNS * BoardLayout.CELL_HEIGHT / 2f + verticalMargin;
            float halfWidth = SimulationRules.ROWS * BoardLayout.CELL_WIDTH / 2f + sideMargin;
            return Mathf.Max(halfHeight, halfWidth / battleCamera.aspect);
        }

        private Vector3 FightPosition()
        {
            Vector3 boardCentre = BoardLayout.CellSpaceToWorld(new Vector2((SimulationRules.COLUMNS - 1) / 2f, (SimulationRules.ROWS - 1) / 2f));
            return new Vector3(boardCentre.x, boardCentre.y + verticalOffset, prepPosition.z);
        }
    }
}
