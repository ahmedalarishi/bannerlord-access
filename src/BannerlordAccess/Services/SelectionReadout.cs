using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// When the line about the formations one commands is said, against the order panel's own
    /// lines (round 150). Opening the panel with no formation chosen makes the game choose them
    /// all (MissionOrderVM.OpenToggleOrder, decompile-verified v1.5.7), and that change came in
    /// the same frame as the panel's line and cut its list off. A readout that follows a line of
    /// the panel in its frame waits behind it; one that line already said is left out.
    /// </summary>
    internal static class SelectionReadout
    {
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
