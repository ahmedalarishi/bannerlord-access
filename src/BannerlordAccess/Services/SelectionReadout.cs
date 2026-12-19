using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// When the line about the formations one commands is said, against the order panel's own
    /// lines (round 150). Opening the panel with no formation chosen makes the game choose them
    /// all (MissionOrderVM.OpenToggleOrder, decompile-verified v1.5.7), and that change came in
    /// the same frame as the panel's line and cut its list off. A readout that follows a line of
    /// the panel in its frame waits behind it; one that line already said is left out. A change
    /// of the selection is owed its readout until a frame takes it, or until a line of the whole
    /// panel names the selection as it stands (round 154).
    /// </summary>
    internal sealed class SelectionReadout
    {
        private bool _owed;

        /// <summary>The readout's priority after what the panel said in the same frame, or null where it is left out.</summary>
        internal static AnnouncementPriority? PriorityAfter(OrderPanelLine panelLine)
        {
            switch (panelLine)
            {
                case OrderPanelLine.WithTheSelection:
                    return null;
                case OrderPanelLine.Other:
                    return AnnouncementPriority.High;
                default:
                    return AnnouncementPriority.Interrupt;
            }
        }

        /// <summary>The game changed the formations one commands: a readout is owed.</summary>
        internal void Changed() => _owed = true;

        /// <summary>
        /// The whole panel was read for a line of its own: the battle's opening, or Ctrl plus O.
        /// Where it has cards, the line names the selection as it stands, "None selected." among
        /// them (OrderPanelWords.Cards), and the readout owed is paid.
        /// </summary>
        internal void Heard(OrderPanel? panel)
        {
            if (panel != null && panel.Cards.Count > 0)
            {
                _owed = false;
            }
        }

        /// <summary>At a frame, after the panel's own line: how the owed readout is said, or null where none is. Taken, it is paid.</summary>
        internal AnnouncementPriority? Take(OrderPanelLine panelLine)
        {
            AnnouncementPriority? priority = _owed ? PriorityAfter(panelLine) : null;
            _owed = false;
            return priority;
        }
    }

    /// <summary>What the order panel said in a frame.</summary>
    internal enum OrderPanelLine
    {
        /// <summary>Nothing.</summary>
        None,

        /// <summary>A line that names the chosen formations: the panel's opening.</summary>
        WithTheSelection,

        /// <summary>Any other line: a set's orders, the way back, the close.</summary>
        Other,
    }
}
