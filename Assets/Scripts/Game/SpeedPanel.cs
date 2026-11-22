using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>The 1x / 2x / 4x buttons of the battle screen. Labels come from GameText; the layout is in Battle.uxml.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class SpeedPanel : MonoBehaviour
    {
        private const string SELECTED_CLASS = "speed-button--selected";

        [SerializeField, Tooltip("The playback whose speed the buttons set.")]
        private BattlePlayback playback;

        [SerializeField, Tooltip("One entry per speed button in the UXML.")]
        private SpeedOption[] options;

        private Button[] buttons;

        private void Start()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            buttons = new Button[options.Length];
            for (int i = 0; i < options.Length; i++)
            {
                SpeedOption option = options[i];
                Button button = root.Q<Button>(option.ButtonName);
                button.text = GameText.Get(option.TextKey);
                button.clicked += () => Select(option.Speed);
                buttons[i] = button;
            }

            Select(playback.Speed);
        }

        private void Select(float speed)
        {
            playback.SetSpeed(speed);
            for (int i = 0; i < options.Length; i++)
            {
                buttons[i].EnableInClassList(SELECTED_CLASS, Mathf.Approximately(options[i].Speed, speed));
            }
        }

        [Serializable]
        private struct SpeedOption
        {
            [SerializeField, Tooltip("The Name of the button in Battle.uxml.")]
            private string buttonName;

            [SerializeField, Tooltip("Text key of the button's label in Text.csv.")]
            private string textKey;

            [SerializeField, Min(0.1f), Tooltip("How many fight seconds pass per real second when this button is picked.")]
            private float speed;

            public string ButtonName => buttonName;
            public string TextKey => textKey;
            public float Speed => speed;
        }
    }
}
