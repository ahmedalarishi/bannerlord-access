using System.Collections.Generic;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The choice of an heir as a list (round 160): the heirs as one selector, each with the words
    /// of its button, then what the window shows beside them of the one chosen, and the button that
    /// ends it (HeirSelectionPopupVM and its prefab, read from the game's code, v1.5.7). The chosen
    /// one's name stands there once more. It is said in the selector alone.
    ///
    /// The window follows a choice in the game's next frame: its CurrentSelectedHero is the heir
    /// before until then (HeirSelectionPopupVM.Update). So the rows go by the button that is
    /// marked. Nothing read is kept.
    /// </summary>
    internal sealed class HeirList : PersonRows
    {
        private const string Mark = "IsSelected";

        private readonly object _window;

        private readonly ListSelector _heirs;

        public HeirList(object window, LogService log)
            : base(log)
        {
            _window = window;
            _heirs = new ListSelector(
                () => "Heir",
                () => string.Empty, // the game opens with the first one chosen, and always has one
                log,
                new ListSelector.Part(Heirs, heir => Listed(Text(heir, "Name"), Text(heir, "RelationToMainHero")), choose: Choose));
        }

        public List<PanelRow> BuildRows()
        {
            var rows = new List<PanelRow>();
            _heirs.AddTo(rows);
            object? chosen = Heirs().Find(heir => Is(heir, Mark));
            rows.Add(FactOf(chosen, "AgeLabel", "Age"));
            rows.Add(FactOf(chosen, "CultureLabel", "Culture"));
            rows.Add(FactOf(chosen, "OccupationLabel", "Occupation"));
            AddTraitsAndSkills(rows, chosen);
            rows.Add(new PanelRow(
                () => Text(_window, "ButtonOkLabel"),
                item: Details(() => null),
                activate: () => Run(_window, "ExecuteSelectHeir")).Marked(RowMarks.SectionStart));
            return rows;
        }

        private List<object> Heirs() => List(_window, "HeirApparents");

        private PanelRow FactOf(object? heir, string label, string value) =>
            Fact(() => LabelValue.Join(Text(_window, label), Text(heir, value)));

        /// <summary>
        /// What a click on an heir's button does: it marks that one, and the list of buttons takes
        /// the mark off every other (ButtonWidget.HandleClick and Container.OnChildSelected, read
        /// from the game's code, v1.5.7).
        /// </summary>
        private void Choose(object chosen)
        {
            foreach (object heir in Heirs())
            {
                Write(heir, Mark, ReferenceEquals(heir, chosen));
            }
        }
    }
}
