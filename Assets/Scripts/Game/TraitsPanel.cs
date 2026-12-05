using System.Collections.Generic;
using System.Text;
using UnityEngine.UIElements;

namespace Autobattler
{
    /// <summary>
    /// The traits panel on the prep screen (Prep.uxml's traits-panel): one row per trait on the board with its colour,
    /// name, count and a chip per breakpoint, and the hover box for the row under the pointer. When a trait reaches a
    /// new breakpoint after a prep change, its row swells, the new chip pops and glows, and a chime plays.
    /// </summary>
    public sealed class TraitsPanel
    {
        private const string ROW_CLASS = "trait-row";
        private const string ROW_DIM_CLASS = "trait-row--dim";
        private const string SWATCH_CLASS = "trait-row__swatch";
        private const string ORIGIN_SWATCH_CLASS = "trait-row__swatch--origin";
        private const string CLASS_BAND_CLASS = "class-band";
        private const string NAME_CLASS = "trait-row__name";
        private const string COUNT_CLASS = "trait-row__count";
        private const string CHIPS_CLASS = "trait-row__chips";
        private const string CHIP_CLASS = "trait-chip";
        private const string CHIP_GLOW_CLASS = "trait-chip--glow";

        private static readonly Dictionary<BreakpointState, string> chipStateClasses = new Dictionary<BreakpointState, string>
        {
            [BreakpointState.Reached] = "trait-chip--reached",
            [BreakpointState.Next] = "trait-chip--next",
            [BreakpointState.Later] = "trait-chip--later",
            [BreakpointState.OutOfReach] = "trait-chip--out",
        };

        private readonly VisualElement panel;
        private readonly VisualElement rowsBox;
        private readonly TraitHoverBox hoverBox;
        private readonly SoundPlayer sounds;
        private readonly TraitFeedbackSettings settings;
        private readonly Dictionary<Trait, int> lastReached = new Dictionary<Trait, int>();
        private readonly Dictionary<Trait, (TraitRow Data, VisualElement Row)> shownRows = new Dictionary<Trait, (TraitRow, VisualElement)>();
        private string shownSignature;
        private bool primed;

        public TraitsPanel(VisualElement root, SoundPlayer sounds, TraitFeedbackSettings settings)
        {
            panel = root.Q("traits-panel");
            rowsBox = panel.Q("traits-rows");
            panel.Q<Label>("traits-title").text = GameText.Get("trait.panel_title");
            hoverBox = new TraitHoverBox(root);
            this.sounds = sounds;
            this.settings = settings;
        }

        /// <summary>Makes the next <see cref="Refresh"/> silent, as when prep first shows: what is reached then is not news.</summary>
        public void Forget()
        {
            primed = false;
        }

        public void HideHover()
        {
            hoverBox.Hide();
        }

        /// <summary>Draws the rows; with <paramref name="celebrate"/>, a trait that reached a new breakpoint since the last draw swells and chimes.</summary>
        public void Refresh(IReadOnlyList<TraitRow> rows, bool celebrate)
        {
            string signature = SignatureOf(rows);
            if (signature == shownSignature)
            {
                primed = true;
                return;
            }

            shownSignature = signature;
            Rebuild(rows);
            bool celebrated = false;
            foreach (TraitRow row in rows)
            {
                lastReached.TryGetValue(row.Trait, out int before);
                if (primed && celebrate && row.ReachedCount > before)
                {
                    Celebrate(shownRows[row.Trait].Row, row.ReachedCount - 1);
                    celebrated = true;
                }
            }

            if (celebrated && sounds != null)
            {
                sounds.Play(SoundCue.TraitChime);
            }

            lastReached.Clear();
            foreach (TraitRow row in rows)
            {
                lastReached[row.Trait] = row.ReachedCount;
            }

            primed = true;
            RefreshHover();
        }

        private void Rebuild(IReadOnlyList<TraitRow> rows)
        {
            rowsBox.Clear();
            shownRows.Clear();
            foreach (TraitRow data in rows)
            {
                VisualElement row = BuildRow(data);
                rowsBox.Add(row);
                shownRows[data.Trait] = (data, row);
            }

            panel.style.display = rows.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private VisualElement BuildRow(TraitRow data)
        {
            var row = new VisualElement();
            row.AddToClassList(ROW_CLASS);
            row.EnableInClassList(ROW_DIM_CLASS, data.ReachedCount == 0);

            var swatch = new VisualElement { pickingMode = PickingMode.Ignore };
            swatch.AddToClassList(SWATCH_CLASS);
            if (data.Trait.IsClass)
            {
                swatch.AddToClassList(CLASS_BAND_CLASS);
                ClassBand.Show(row, data.Trait.Class);
            }
            else
            {
                swatch.AddToClassList(ORIGIN_SWATCH_CLASS);
            }

            row.Add(swatch);
            row.Add(NewLabel(TraitText.NameOf(data.Trait), NAME_CLASS));
            row.Add(NewLabel(data.Count.ToString(), COUNT_CLASS));

            var chips = new VisualElement { pickingMode = PickingMode.Ignore };
            chips.AddToClassList(CHIPS_CLASS);
            for (int i = 0; i < data.States.Count; i++)
            {
                Label chip = NewLabel(data.Trait.Breakpoint(i).ToString(), CHIP_CLASS);
                chip.AddToClassList(chipStateClasses[data.States[i]]);
                chips.Add(chip);
            }

            row.Add(chips);
            row.RegisterCallback<PointerEnterEvent>(_ => hoverBox.Show(data, row));
            row.RegisterCallback<PointerLeaveEvent>(_ => hoverBox.Hide());
            return row;
        }

        private void Celebrate(VisualElement row, int chipIndex)
        {
            PanelMotion.Pulse(row, settings.RowPulseSeconds, settings.RowPulseScale);
            VisualElement chip = row.Q(className: CHIPS_CLASS)[chipIndex];
            chip.AddToClassList(CHIP_GLOW_CLASS);
            PanelMotion.Pop(chip, settings.ChipPopSeconds, settings.ChipPopOvershoot);
            PanelTween.Run(chip, settings.ChipGlowSeconds, _ => { }, () => chip.RemoveFromClassList(CHIP_GLOW_CLASS));
        }

        /// <summary>The rows were redrawn under the pointer: the box follows its trait's new row, or hides when the trait left the board.</summary>
        private void RefreshHover()
        {
            if (!hoverBox.Shown.HasValue)
            {
                return;
            }

            if (shownRows.TryGetValue(hoverBox.Shown.Value, out (TraitRow Data, VisualElement Row) shown))
            {
                shown.Row.schedule.Execute(() => hoverBox.Show(shown.Data, shown.Row));
            }
            else
            {
                hoverBox.Hide();
            }
        }

        private static Label NewLabel(string text, string styleClass)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(styleClass);
            return label;
        }

        private static string SignatureOf(IReadOnlyList<TraitRow> rows)
        {
            var text = new StringBuilder();
            foreach (TraitRow row in rows)
            {
                text.Append(row.Trait).Append(':').Append(row.Count);
                foreach (BreakpointState state in row.States)
                {
                    text.Append(',').Append((int)state);
                }

                text.Append(':').Append(string.Join(",", row.UnitNameKeys)).Append(';');
            }

            return text.ToString();
        }
    }
}
